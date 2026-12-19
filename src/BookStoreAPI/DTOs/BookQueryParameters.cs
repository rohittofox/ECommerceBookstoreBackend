using System.ComponentModel.DataAnnotations;

namespace BookStoreAPI.DTOs;

/// <summary>
/// Query-string options for GET /api/books, e.g. ?search=clean&amp;category=Programming&amp;pageNumber=1&amp;pageSize=10
/// </summary>
public class BookQueryParameters
{
    // Optional: books whose title contains this text.
    public string? Search { get; set; }

    // Optional: books in exactly this category.
    public string? Category { get; set; }

    // 1-based page number. The upper limit also prevents integer overflow when skipping rows.
    [Range(1, 1000000, ErrorMessage = "pageNumber must be 1 or greater.")]
    public int PageNumber { get; set; } = 1;

    // Capped at 50 so a client can't request the whole table in one call.
    [Range(1, 50, ErrorMessage = "pageSize must be between 1 and 50.")]
    public int PageSize { get; set; } = 10;
}
