using Biblioteca2.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

public class BooksController : Controller
{
    private readonly LibraryContext _context;
    private readonly ILogger<BooksController> _logger;

    public BooksController(LibraryContext context, ILogger<BooksController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // GET: BOOKS (Misiunea 1 - comentată)
    //public async Task<IActionResult> Index()
    //{
    //    var sw = Stopwatch.StartNew();

    //    // === VARIANTA A (fără Include) ===
    //    //var books = await _context.Book.ToListAsync();
    //    //var rows = books.Select(b => new BookRow(b.Title,
    //    //        b.Author?.LastName ?? "(gol)", b.Orders.Count)).ToList();

    //    // === VARIANTA B (eager loading - comentată) ===
    //    //var books = await _context.Book
    //    //    .Include(b => b.Author).Include(b => b.Orders)
    //    //    .ToListAsync();
    //    //var rows = books.Select(b => new BookRow(b.Title,
    //    //        b.Author?.LastName ?? "(gol)", b.Orders.Count)).ToList();

    //    // === VARIANTA C (încărcare explicită în buclă - comentată) ===
    //    //var books = await _context.Book.ToListAsync();
    //    //foreach (var b in books)
    //    //{
    //    //    var e = _context.Entry(b);
    //    //    await e.Reference(x => x.Author).LoadAsync();
    //    //    await e.Collection(x => x.Orders).LoadAsync();
    //    //}
    //    //var rows = books.Select(b => new BookRow(b.Title,
    //    //       b.Author?.LastName ?? "(gol)", b.Orders.Count)).ToList();

    //    // === VARIANTA D (proiecție - activă) ===
    //    var rows = await _context.Book
    //       .Select(b => new BookRow(b.Title,
    //           b.Author!.FirstName + " " + b.Author.LastName,
    //           b.Orders.Count))
    //         .ToListAsync();

    //    _logger.LogInformation("Index: {Ms} ms", sw.ElapsedMilliseconds);
    //    return View(rows);
    //}

    // GET: BOOKS (Misiunea 3 - versiunea 1: proiecție, sortare și căutare - comentată)
    //public async Task<IActionResult> Index(string? sortOrder, string? searchString)
    //{
    //    ViewData["TitleSortParm"] = sortOrder == "title" ? "title_desc" : "title";
    //    ViewData["PriceSortParm"] = sortOrder == "price" ? "price_desc" : "price";
    //    ViewData["CurrentFilter"] = searchString;

    //    var books = _context.Book.AsQueryable();

    //    if (!string.IsNullOrEmpty(searchString))
    //        books = books.Where(b => b.Title.Contains(searchString));

    //    books = sortOrder switch
    //    {
    //        "title"      => books.OrderBy(b => b.Title),
    //        "title_desc" => books.OrderByDescending(b => b.Title),
    //        "price"      => books.OrderBy(b => b.Price),
    //        "price_desc" => books.OrderByDescending(b => b.Price),
    //        _            => books.OrderByDescending(b => b.Year) // [V2] B0: an, descrescător
    //    };

    //    var rows = await books
    //        .Select(b => new BookListItem(b.ID, b.Title,
    //            b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
    //            b.Genre != null ? b.Genre.Name : "",
    //            b.Price, b.Orders.Count))
    //        .ToListAsync();

    //    return View(rows);
    //}

    // GET: BOOKS (Misiunea 3 - versiunea 2: paginare + sortare fără sortare autor - comentată)
    //public async Task<IActionResult> Index(string? sortOrder, string? currentFilter,
    //                                       string? searchString, int? pageNumber)
    //{
    //    ViewData["CurrentSort"] = sortOrder;
    //    ViewData["TitleSortParm"] = sortOrder == "title" ? "title_desc" : "title";
    //    ViewData["PriceSortParm"] = sortOrder == "price" ? "price_desc" : "price";

    //    if (searchString != null) pageNumber = 1;
    //    else searchString = currentFilter;
    //    ViewData["CurrentFilter"] = searchString;

    //    var books = _context.Book.AsQueryable();

    //    if (!string.IsNullOrEmpty(searchString))
    //        books = books.Where(b => b.Title.Contains(searchString));

    //    books = sortOrder switch
    //    {
    //        "title" => books.OrderBy(b => b.Title),
    //        "title_desc" => books.OrderByDescending(b => b.Title),
    //        "price" => books.OrderBy(b => b.Price),
    //        "price_desc" => books.OrderByDescending(b => b.Price),
    //        _ => books.OrderByDescending(b => b.Year) // [V2] B0: an, descrescător
    //    };

    //    var rows = books
    //        .Select(b => new BookListItem(b.ID, b.Title,
    //            b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
    //            b.Genre != null ? b.Genre.Name : "",
    //            b.Price, b.Orders.Count));

    //    const int pageSize = 9; // [V1] A4: 9 cărți pe pagină
    //    return View(await PaginatedList<BookListItem>.CreateAsync(rows, pageNumber ?? 1, pageSize));
    //}

    // GET: BOOKS (Misiunea 3 - versiunea 3: paginare + sortare inclusiv după autor, fără filtru autor - comentată)
    //public async Task<IActionResult> Index(string? sortOrder, string? currentFilter,
    //                                       string? searchString, int? pageNumber)
    //{
    //    ViewData["CurrentSort"] = sortOrder;
    //    ViewData["TitleSortParm"] = sortOrder == "title" ? "title_desc" : "title";
    //    ViewData["AuthorSortParm"] = sortOrder == "author" ? "author_desc" : "author";
    //    ViewData["PriceSortParm"] = sortOrder == "price" ? "price_desc" : "price";

    //    if (searchString != null) pageNumber = 1;
    //    else searchString = currentFilter;
    //    ViewData["CurrentFilter"] = searchString;

    //    var books = _context.Book.AsQueryable();

    //    if (!string.IsNullOrEmpty(searchString))
    //        books = books.Where(b => b.Title.Contains(searchString));

    //    books = sortOrder switch
    //    {
    //        "title"       => books.OrderBy(b => b.Title),
    //        "title_desc"  => books.OrderByDescending(b => b.Title),
    //        "author"      => books.OrderBy(b => b.Author!.LastName).ThenBy(b => b.Author!.FirstName),
    //        "author_desc" => books.OrderByDescending(b => b.Author!.LastName).ThenByDescending(b => b.Author!.FirstName),
    //        "price"       => books.OrderBy(b => b.Price),
    //        "price_desc"  => books.OrderByDescending(b => b.Price),
    //        _             => books.OrderByDescending(b => b.Year) // [V2] B0: an, descrescător
    //    };

    //    var rows = books
    //        .Select(b => new BookListItem(b.ID, b.Title,
    //            b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
    //            b.Genre != null ? b.Genre.Name : "",
    //            b.Price, b.Orders.Count));

    //    const int pageSize = 9; // [V1] A4: 9 cărți pe pagină
    //    return View(await PaginatedList<BookListItem>.CreateAsync(rows, pageNumber ?? 1, pageSize));
    //}

    // GET: BOOKS (Misiunea 3 - versiunea 4: paginare + sortare + căutare + [V3] A4 filtru după autor)
    public async Task<IActionResult> Index(string? sortOrder, string? currentFilter,
                                           string? searchString, int? authorId, int? pageNumber)
    {
        ViewData["CurrentSort"] = sortOrder;
        ViewData["TitleSortParm"] = sortOrder == "title" ? "title_desc" : "title";
        ViewData["AuthorSortParm"] = sortOrder == "author" ? "author_desc" : "author";
        ViewData["PriceSortParm"] = sortOrder == "price" ? "price_desc" : "price";

        if (searchString != null) pageNumber = 1;
        else searchString = currentFilter;

        ViewData["CurrentFilter"] = searchString;
        ViewData["CurrentAuthor"] = authorId;
        ViewData["AuthorID"] = new SelectList(
            _context.Author.OrderBy(a => a.LastName).ThenBy(a => a.FirstName),
            "ID", "FullName", authorId);

        var books = _context.Book.AsQueryable();

        if (!string.IsNullOrEmpty(searchString))
            books = books.Where(b => b.Title.Contains(searchString));

        if (authorId.HasValue)
            books = books.Where(b => b.AuthorID == authorId.Value);

        books = sortOrder switch
        {
            "title" => books.OrderBy(b => b.Title),
            "title_desc" => books.OrderByDescending(b => b.Title),
            "author" => books.OrderBy(b => b.Author!.LastName).ThenBy(b => b.Author!.FirstName),
            "author_desc" => books.OrderByDescending(b => b.Author!.LastName).ThenByDescending(b => b.Author!.FirstName),
            "price" => books.OrderBy(b => b.Price),
            "price_desc" => books.OrderByDescending(b => b.Price),
            _ => books.OrderByDescending(b => b.Year) // [V2] B0: an, descrescător
        };

        var rows = books
            .Select(b => new BookListItem(b.ID, b.Title,
                b.Author != null ? b.Author.FirstName + " " + b.Author.LastName : "",
                b.Genre != null ? b.Genre.Name : "",
                b.Price, b.Orders.Count));

        const int pageSize = 9; // [V1] A4: 9 cărți pe pagină
        return View(await PaginatedList<BookListItem>.CreateAsync(rows, pageNumber ?? 1, pageSize));
    }

    // GET: BOOKS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        // === VARIANTA VECHE (fără Include - comentată) ===
        //var book = await _context.Book
        //    .FirstOrDefaultAsync(m => m.ID == id);

        // === VARIANTA NOUĂ (Misiunea 3: Include Author, Genre, Orders -> Customer) ===
        var book = await _context.Book
            .Include(b => b.Author)
            .Include(b => b.Genre)
            .Include(b => b.Orders).ThenInclude(o => o.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.ID == id);

        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    // GET: BOOKS/Create
    public IActionResult Create()
    {
        ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName");
        ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name");
        return View();
    }

    // POST: BOOKS/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ID,Title,Year,Price,Description,AuthorID,GenreID")] Book book)
    {
        if (ModelState.IsValid)
        {
            _context.Add(book);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName", book.AuthorID);
        ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name", book.GenreID);
        return View(book);
    }

    // GET: BOOKS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Book.FindAsync(id);
        if (book == null)
        {
            return NotFound();
        }

        var vm = new BookEditViewModel
        {
            ID = book.ID,
            Title = book.Title,
            Year = book.Year,
            Price = book.Price,
            Description = book.Description,
            AuthorID = book.AuthorID,
            GenreID = book.GenreID
        };

        ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName", book.AuthorID);
        ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name", book.GenreID);
        return View(vm);
    }

    // POST: BOOKS/Edit/5 — Apărarea 3: [Bind] (comentată; nu previne pierderea lui Description/Year la _context.Update)
    //[HttpPost, ValidateAntiForgeryToken]
    //public async Task<IActionResult> Edit(int id, [Bind("ID,Title,Price,AuthorID,GenreID")] Book book)
    //{
    //    if (id != book.ID) return NotFound();
    //    _context.Update(book);
    //    await _context.SaveChangesAsync();
    //    return RedirectToAction(nameof(Index));
    //}

    // POST: BOOKS/Edit/5 — Apărarea 2: ViewModel (activă)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookEditViewModel vm)
    {
        if (id != vm.ID) return NotFound();

        if (!ModelState.IsValid)
        {
            ViewData["AuthorID"] = new SelectList(_context.Author.OrderBy(a => a.LastName), "ID", "FullName", vm.AuthorID);
            ViewData["GenreID"] = new SelectList(_context.Genre.OrderBy(g => g.Name), "ID", "Name", vm.GenreID);
            return View(vm);
        }

        var book = await _context.Book.FindAsync(id);
        if (book is null) return NotFound();

        book.Title = vm.Title;
        book.Year = vm.Year;
        book.Price = vm.Price;
        book.Description = vm.Description;
        book.AuthorID = vm.AuthorID;
        book.GenreID = vm.GenreID;

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: BOOKS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var book = await _context.Book
            .FirstOrDefaultAsync(m => m.ID == id);
        if (book == null)
        {
            return NotFound();
        }

        return View(book);
    }

    // POST: BOOKS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var book = await _context.Book.FindAsync(id);
        if (book != null)
        {
            _context.Book.Remove(book);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool BookExists(int? id)
    {
        return _context.Book.Any(e => e.ID == id);
    }
}