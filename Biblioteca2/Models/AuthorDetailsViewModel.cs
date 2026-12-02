namespace Biblioteca2.Models;

public record AuthorBookRow(
    int ID,
    string Title,
    string Genre,
    decimal Price,
    int OrdersCount
);

public class AuthorDetailsViewModel
{
    public int ID { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";

    public List<AuthorBookRow> Books { get; set; } = new();
    public int TotalOrders { get; set; }

    // [V4] B0: cea mai comandată carte a autorului (calculată în SQL)
    public string? MostOrderedBookTitle { get; set; }
    public int MostOrderedBookCount { get; set; }
}