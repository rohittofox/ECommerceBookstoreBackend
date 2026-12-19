using System.ComponentModel.DataAnnotations;
using BookStoreAPI.Models;

namespace BookStoreAPI.DTOs;

/// <summary>
/// The JSON body accepted by PATCH /api/orders/{id}/status, e.g. { "status": "Paid" }.
/// </summary>
public class UpdateOrderStatusDto
{
    // Nullable + [Required] so that a missing value is rejected
    // instead of silently becoming the enum default (Pending).
    // EnumDataType rejects numbers that aren't a real status (e.g. 99).
    [Required]
    [EnumDataType(typeof(OrderStatus))]
    public OrderStatus? Status { get; set; }
}
