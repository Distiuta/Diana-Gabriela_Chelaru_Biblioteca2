using Biblioteca2.Api;
using Biblioteca2.Data;
using Biblioteca2.Models;
using Biblioteca2.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.ML;
using OllamaSharp;
using Scalar.AspNetCore;


var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("LibraryContext") ?? throw new InvalidOperationException("Connection string 'LibraryContext' not found.");

// Interceptor EF Core pentru numărarea interogărilor SQL (Proiect Întrebarea #6)
builder.Services.AddScoped<SqlQueryCounter>();
builder.Services.AddScoped<SqlQueryCountInterceptor>();
builder.Services.AddScoped<BookLoadBenchmark>();

builder.Services.AddDbContext<LibraryContext>((sp, options) =>
    options.UseSqlServer(connectionString)
           .AddInterceptors(sp.GetRequiredService<SqlQueryCountInterceptor>()));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddValidation();   // validare automată pentru Minimal API
builder.Services.AddOpenApi();      // generează documentul OpenAPI (/openapi/v1.json)

// Clientul de chat Ollama (Microsoft.Extensions.AI)
IChatClient chat = new OllamaApiClient(new Uri("http://localhost:11434"), "llama3.2");
builder.Services.AddChatClient(chat);

// Modelul ML.NET pentru recomandări
builder.Services
    .AddPredictionEnginePool<BookRating, BookRatingPrediction>()
    .FromFile(modelName: "BookRecommender",
              filePath: "MLModels/BookRecommender.zip",
              watchForChanges: true);

// Modelul ML.NET pentru clasificarea genului (Misiunea 4)
builder.Services
    .AddPredictionEnginePool<BookText, GenrePrediction>()
    .FromFile(modelName: "GenreClassifier",
              filePath: "MLModels/GenreClassifier.zip",
              watchForChanges: true);

builder.Services.AddScoped<RecommenderTrainer>();

// Servicii gRPC (Misiunea 2)
builder.Services.AddGrpc();
builder.Services.AddScoped<RecommendationService>();

// Server MCP
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Servicii RAG (Misiunea 2)
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(
    new OllamaApiClient(new Uri("http://localhost:11434"), "embeddinggemma"));
builder.Services.AddSingleton<DocumentIndex>();

var app = builder.Build();

app.MapOpenApi();
app.MapScalarApiReference();        // activează interfața web la /scalar

app.MapLibraryApi();
app.MapGrpcService<RecommenderGrpcService>();
app.MapMcp("/mcp");

// Cele două endpoint-uri AI
app.MapPost("/api/v2/books/{id:int}/pitch", async (int id, LibraryContext db, IChatClient ai) =>
{
    var b = await db.Book.Include(x => x.Author).Include(x => x.Genre)
                         .FirstOrDefaultAsync(x => x.ID == id);
    if (b is null) return Results.NotFound();

    List<ChatMessage> messages =
    [
        new(ChatRole.System, "Ești bibliotecar. Răspunde în română, în cel mult 2 propoziții."),
        new(ChatRole.User, $"Recomandă „{b.Title}” de {b.Author?.FullName} " +
                           $"({b.Genre?.Name}). Descriere: {b.Description}")
    ];
    ChatResponse r = await ai.GetResponseAsync(messages);
    return Results.Ok(new { b.Title, Pitch = r.Text });
});

app.MapGet("/api/v2/ask", async (string q, IChatClient ai) =>
    (await ai.GetResponseAsync(q)).Text);

// Endpoint recomandări + Cold Start (Misiunea 3)
app.MapGet("/api/v2/readers/{id:int}/recommendations",
    async (int id, int? top, LibraryContext db,
           PredictionEnginePool<BookRating, BookRatingPrediction> pool) =>
    {
        var n = Math.Clamp(top ?? 5, 1, 20);

        var rated = await db.Rating.Where(r => r.ReaderId == id)
                                   .Select(r => r.BookID).ToListAsync();
        var candidates = await db.Book.AsNoTracking()
            .Where(b => !rated.Contains(b.ID))
            .Select(b => new { b.ID, b.Title }).ToListAsync();

        var recs = candidates
            .Select(b => new RecommendationDto(b.ID, b.Title,
                pool.Predict("BookRecommender",
                    new BookRating { UserId = id, BookId = b.ID }).Score, false))
            .Where(r => !float.IsNaN(r.Score))
            .OrderByDescending(r => r.Score)
            .Take(n).ToList();

        if (recs.Count == 0) // cold start
        {
            // REGULA R3: cea mai mare medie, cu minimum N evaluări (N = 170)
            int minRatings = 170;
            recs = await db.Rating.AsNoTracking()
                .GroupBy(r => new { r.BookID, r.Book.Title })
                .Where(g => g.Count() >= minRatings)
                .OrderByDescending(g => g.Average(x => x.Stars))
                .Take(n)
                .Select(g => new RecommendationDto(g.Key.BookID, g.Key.Title, (float)g.Average(x => x.Stars), true))
                .ToListAsync();
        }

        return TypedResults.Ok(recs);
    })
.WithTags("Recomandări");

// Endpoint benchmark EF Core pentru 10.000 de cărți (Proiect Întrebarea #6)
app.MapGet("/api/benchmark/10000", async (BookLoadBenchmark bench, IWebHostEnvironment env) =>
{
    var csvPath = Path.Combine(env.ContentRootPath, "carti_10000.csv");
    int totalBooks = await bench.ImportCsvAsync(csvPath);
    var results = await bench.RunAllAsync();
    return Results.Ok(new { totalBooks, results });
}).WithTags("Benchmark");

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    db.Database.Migrate();          // aplică migrările (înlocuiește Update-Database)
    LibrarySeed.Seed(db);

    // Comentat pentru a evita indexarea a 10.000 de cărți în Ollama la fiecare pornire
    var index = scope.ServiceProvider.GetRequiredService<DocumentIndex>();
    // await index.BuildAsync(db, Path.Combine(app.Environment.ContentRootPath, "Docs", "regulament.md"));
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "start",
    pattern: "start",
    defaults: new { controller = "Home", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();