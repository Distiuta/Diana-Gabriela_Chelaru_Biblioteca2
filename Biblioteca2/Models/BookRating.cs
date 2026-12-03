using Microsoft.ML.Data;

namespace Biblioteca2.Models;

public class BookRating
{
    [LoadColumn(0)] public float UserId { get; set; }
    [LoadColumn(1)] public float BookId { get; set; }
    [LoadColumn(2)] public float Label { get; set; }
}