using Microsoft.EntityFrameworkCore;

namespace Biblioteca2.Models
{
    public class Author
    {
        public int ID { get; set; }
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string FullName => $"{FirstName} {LastName}";   // nemapată la bd
        public ICollection<Book> Books { get; set; } = [];
    }

    public class Book
    {
        public int ID { get; set; }
        public string Title { get; set; } = "";
        public int Year { get; set; }
        [Precision(10, 2)]                       // using Microsoft.EntityFrameworkCore;
        public decimal Price { get; set; }
        public string? Description { get; set; }
        public bool IsFeatured { get; set; }

        public int? AuthorID { get; set; }
        public Author? Author { get; set; }
        public int? GenreID { get; set; }
        public Genre? Genre { get; set; }

        public ICollection<Order> Orders { get; set; } = [];
        public ICollection<Publisher> Publishers { get; set; } = [];
    }

    public class Genre
    {
        public int ID { get; set; }
        public string Name { get; set; } = "";
        public ICollection<Book> Books { get; set; } = [];
    }

    public class Publisher                        // n-n FĂRĂ date proprii
    {
        public int ID { get; set; }
        public string Name { get; set; } = "";
        public ICollection<Book> Books { get; set; } = [];
    }

    public class Customer
    {
        public int CustomerID { get; set; }
        public string Name { get; set; } = "";
        public string Adress { get; set; } = "";
        public DateTime BirthDate { get; set; }
        public ICollection<Order> Orders { get; set; } = [];
    }

    public class Order                            // n-n CU date proprii
    {
        public int OrderID { get; set; }
        public int CustomerID { get; set; }
        public int BookID { get; set; }
        public DateTime OrderDate { get; set; }
        public Customer Customer { get; set; } = null!;
        public Book Book { get; set; } = null!;
    }


}
