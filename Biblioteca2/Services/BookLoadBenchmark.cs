using System.Diagnostics;
using Biblioteca2.Models;
using Microsoft.EntityFrameworkCore;

namespace Biblioteca2.Services;

public record BenchmarkResult(string Configuratie, string Descriere, long TimpMs, int InterogariSql, int Randuri);

public class BookLoadBenchmark(
    LibraryContext db,
    SqlQueryCounter counter,
    ILogger<BookLoadBenchmark> logger)
{
    public async Task<int> ImportCsvAsync(string csvPath)
    {
        if (!File.Exists(csvPath))
            throw new FileNotFoundException($"Nu am găsit fișierul {csvPath}");

        int existente = await db.Book.CountAsync();
        if (existente < 10000)
        {
            var autoriExistenti = await db.Author
                .ToDictionaryAsync(a => $"{a.FirstName}|{a.LastName}", StringComparer.OrdinalIgnoreCase);
            var genuriExistente = await db.Genre
                .ToDictionaryAsync(g => g.Name, StringComparer.OrdinalIgnoreCase);

            var linii = await File.ReadAllLinesAsync(csvPath);
            var cartiNoi = new List<Book>(10000);

            foreach (var linie in linii.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(linie)) continue;
                var col = linie.Split(',');
                if (col.Length < 7) continue;

                string title = col[0].Trim();
                string firstName = col[1].Trim();
                string lastName = col[2].Trim();
                string genreName = col[3].Trim();
                decimal price = decimal.Parse(col[4].Trim());
                int year = int.Parse(col[5].Trim());
                string description = string.Join(",", col.Skip(6)).Trim();

                string authorKey = $"{firstName}|{lastName}";
                if (!autoriExistenti.TryGetValue(authorKey, out var author))
                {
                    author = new Author { FirstName = firstName, LastName = lastName };
                    db.Author.Add(author);
                    autoriExistenti[authorKey] = author;
                }

                if (!genuriExistente.TryGetValue(genreName, out var genre))
                {
                    genre = new Genre { Name = genreName };
                    db.Genre.Add(genre);
                    genuriExistente[genreName] = genre;
                }

                cartiNoi.Add(new Book
                {
                    Title = title,
                    Author = author,
                    Genre = genre,
                    Price = price,
                    Year = year,
                    Description = description
                });
            }

            db.Book.AddRange(cartiNoi);
            await db.SaveChangesAsync();
        }

        // Adăugăm comenzi de test dacă nu există deja cel puțin 2.000
        if (await db.Order.CountAsync() < 2000)
        {
            var customer = await db.Customer.FirstOrDefaultAsync();
            if (customer == null)
            {
                customer = new Customer { Name = "Cititor Benchmark", Adress = "Cluj-Napoca", BirthDate = new DateTime(2000, 1, 1) };
                db.Customer.Add(customer);
                await db.SaveChangesAsync();
            }

            var cartiPentruComenzi = await db.Book.OrderBy(b => b.ID).Take(2000).ToListAsync();
            var comenziNoi = new List<Order>(4000);
            foreach (var b in cartiPentruComenzi)
            {
                comenziNoi.Add(new Order { BookID = b.ID, CustomerID = customer.CustomerID, OrderDate = DateTime.Today });
                comenziNoi.Add(new Order { BookID = b.ID, CustomerID = customer.CustomerID, OrderDate = DateTime.Today.AddDays(-1) });
            }
            db.Order.AddRange(comenziNoi);
            await db.SaveChangesAsync();
        }

        return await db.Book.CountAsync();
    }

    public async Task<List<BenchmarkResult>> RunAllAsync()
    {
        var rezultate = new List<BenchmarkResult>();

        // Încălzire (warm-up) conexiune SQL
        _ = await db.Book.AsNoTracking().Take(10).ToListAsync();
        db.ChangeTracker.Clear();

        // ---------------- C1: Include (referința comună) ----------------
        counter.Reset();
        var sw = Stopwatch.StartNew();
        var c1Entities = await db.Book
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.Orders)
            .ToListAsync();
        var c1Rows = c1Entities.Select(b => new BookListItem(
            b.ID, b.Title,
            b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
            b.Genre != null ? b.Genre.Name : "",
            b.Price, b.Orders.Count)).ToList();
        sw.Stop();
        rezultate.Add(new BenchmarkResult("C1", "Include (Author, Genre, Orders)", sw.ElapsedMilliseconds, counter.Count, c1Rows.Count));
        db.ChangeTracker.Clear();

        // ---------------- C2: Include + AsSplitQuery ----------------
        counter.Reset();
        sw.Restart();
        var c2Entities = await db.Book
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.Orders)
            .AsSplitQuery()
            .ToListAsync();
        var c2Rows = c2Entities.Select(b => new BookListItem(
            b.ID, b.Title,
            b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
            b.Genre != null ? b.Genre.Name : "",
            b.Price, b.Orders.Count)).ToList();
        sw.Stop();
        rezultate.Add(new BenchmarkResult("C2", "Include + AsSplitQuery()", sw.ElapsedMilliseconds, counter.Count, c2Rows.Count));
        db.ChangeTracker.Clear();

        // ---------------- C3: Proiecție Select + AsNoTracking ----------------
        counter.Reset();
        sw.Restart();
        var c3Rows = await db.Book
            .AsNoTracking()
            .Select(b => new BookListItem(
                b.ID, b.Title,
                b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
                b.Genre != null ? b.Genre.Name : "",
                b.Price, b.Orders.Count))
            .ToListAsync();
        sw.Stop();
        rezultate.Add(new BenchmarkResult("C3", "Proiecție Select + AsNoTracking()", sw.ElapsedMilliseconds, counter.Count, c3Rows.Count));

        logger.LogInformation("========== BENCHMARK EF CORE (10.000 CĂRȚI) ==========");
        foreach (var r in rezultate)
        {
            logger.LogInformation("{Config} ({Desc}): {Ms} ms | {Queries} interogări SQL | {Rows} rânduri",
                r.Configuratie, r.Descriere, r.TimpMs, r.InterogariSql, r.Randuri);
        }
        logger.LogInformation("======================================================");

        return rezultate;
    }
}