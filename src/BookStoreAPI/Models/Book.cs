using System.ComponentModel.DataAnnotations;

namespace BookStoreAPI.Models;

/// <summary>
/// A book for sale. Maps to the "Books" table.
/// </summary>
public class Book
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Author { get; set; } = string.Empty;

    // Optional, so the type is nullable (string?) and the column allows NULL.
    [MaxLength(2000)]
    public string? Description { get; set; }

    // Precision (10,2) is configured in AppDbContext.
    [Range(0.01, 100000)]
    public decimal Price { get; set; }

    // Number of copies available.
    [Range(0, int.MaxValue)]
    public int Stock { get; set; }

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    // Navigation property: every order line that contains this book.
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
