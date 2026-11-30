using Microsoft.EntityFrameworkCore;

public class LibraryContext(DbContextOptions<LibraryContext> options) : DbContext(options)
{
    public DbSet<Biblioteca2.Models.Book> Book { get; set; } = default!;
}
