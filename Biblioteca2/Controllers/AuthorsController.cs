using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Biblioteca2.Models;

public class AuthorsController : Controller
{
    private readonly LibraryContext _context;

    public AuthorsController(LibraryContext context)
    {
        _context = context;
    }

    // GET: AUTHORS
    public async Task<IActionResult> Index()
    {
        return View(await _context.Author.ToListAsync());
    }

    // GET: AUTHORS/Details/5 (vechea variantă - comentată)
    //public async Task<IActionResult> Details(int? id)
    //{
    //    if (id == null)
    //    {
    //        return NotFound();
    //    }

    //    var author = await _context.Author
    //        .FirstOrDefaultAsync(m => m.ID == id);
    //    if (author == null)
    //    {
    //        return NotFound();
    //    }

    //    return View(author);
    //}

    // GET: AUTHORS/Details/5 (Misiunea 3: proiecție SQL + [V4] B0 cea mai comandată carte a autorului)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var vm = await _context.Author
            .Where(a => a.ID == id)
            .Select(a => new AuthorDetailsViewModel
            {
                ID = a.ID,
                FirstName = a.FirstName,
                LastName = a.LastName,
                Books = a.Books
                    .OrderBy(b => b.Title)
                    .Select(b => new AuthorBookRow(
                        b.ID,
                        b.Title,
                        b.Genre != null ? b.Genre.Name : "",
                        b.Price,
                        b.Orders.Count))
                    .ToList(),
                TotalOrders = a.Books.SelectMany(b => b.Orders).Count(),
                MostOrderedBookTitle = a.Books
                    .OrderByDescending(b => b.Orders.Count)
                    .ThenBy(b => b.Title)
                    .Select(b => b.Title)
                    .FirstOrDefault(),
                MostOrderedBookCount = a.Books
                    .OrderByDescending(b => b.Orders.Count)
                    .Select(b => b.Orders.Count)
                    .FirstOrDefault()
            })
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (vm == null)
        {
            return NotFound();
        }

        return View(vm);
    }

    // GET: AUTHORS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: AUTHORS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ID,FirstName,LastName,FullName,Books")] Author author)
    {
        if (ModelState.IsValid)
        {
            _context.Add(author);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(author);
    }

    // GET: AUTHORS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var author = await _context.Author.FindAsync(id);
        if (author == null)
        {
            return NotFound();
        }
        return View(author);
    }

    // POST: AUTHORS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int? id, [Bind("ID,FirstName,LastName,FullName,Books")] Author author)
    {
        if (id != author.ID)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(author);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!AuthorExists(author.ID))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            return RedirectToAction(nameof(Index));
        }
        return View(author);
    }

    // GET: AUTHORS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var author = await _context.Author
            .FirstOrDefaultAsync(m => m.ID == id);
        if (author == null)
        {
            return NotFound();
        }

        return View(author);
    }

    // POST: AUTHORS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int? id)
    {
        var author = await _context.Author.FindAsync(id);
        if (author != null)
        {
            _context.Author.Remove(author);
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private bool AuthorExists(int? id)
    {
        return _context.Author.Any(e => e.ID == id);
    }
}