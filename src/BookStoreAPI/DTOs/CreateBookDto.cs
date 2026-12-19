using System.ComponentModel.DataAnnotations;

namespace BookStoreAPI.DTOs;

/// <summary>
/// The JSON body accepted by POST /api/books.
/// There is no Id: the database generates it.
/// </summary>
public class CreateBookDto
{
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Author { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    // decimal-typed Range so 0.01 is compared exactly (no floating-point surprises).
    [Range(typeof(decimal), "0.01", "100000", ErrorMessage = "Price must be between 0.01 and 100000.")]
    public decimal Price { get; set; }

    [Range(0, 1000000, ErrorMessage = "Stock must be between 0 and 1,000,000.")]
    public int Stock { get; set; }

    [Required]
    [StringLength(100)]
    public string Category { get; set; } = string.Empty;
}
