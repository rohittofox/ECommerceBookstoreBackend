using System.ComponentModel.DataAnnotations;
using BookStoreAPI.Models;

namespace BookStoreAPI.DTOs;

/// <summary>
/// Query-string options for GET /api/orders, e.g. ?status=Pending&amp;pageNumber=1&amp;pageSize=10
/// </summary>
public class OrderQueryParameters
{
    // Optional: only orders with this status.
    public OrderStatus? Status { get; set; }

    [Range(1, 1000000, ErrorMessage = "pageNumber must be 1 or greater.")]
    public int PageNumber { get; set; } = 1;

    [Range(1, 50, ErrorMessage = "pageSize must be between 1 and 50.")]
    public int PageSize { get; set; } = 10;
}
