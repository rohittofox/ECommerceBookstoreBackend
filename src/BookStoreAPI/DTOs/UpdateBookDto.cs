using System.ComponentModel.DataAnnotations;

namespace BookStoreAPI.DTOs;

/// <summary>
/// The JSON body accepted by PUT /api/books/{id}.
/// PUT replaces the whole book, so every field is sent again.
/// It has the same fields as CreateBookDto today, but is a separate class so
/// the two can evolve independently (e.g. a future "IsAvailable" flag on update only).
/// </summary>
public class UpdateBookDto
{
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Author { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "100000", ErrorMessage = "Price must be between 0.01 and 100000.")]
    public decimal Price { get; set; }

    [Range(0, 1000000, ErrorMessage = "Stock must be between 0 and 1,000,000.")]
    public int Stock { get; set; }

    [Required]
    [StringLength(100)]
    public string Category { get; set; } = string.Empty;
}
