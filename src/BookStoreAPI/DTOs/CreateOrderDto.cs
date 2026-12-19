using System.ComponentModel.DataAnnotations;

namespace BookStoreAPI.DTOs;

/// <summary>
/// One requested line in a new order. The client sends only WHICH book and HOW MANY.
/// It never sends a price: the server looks the price up.
/// </summary>
public class CreateOrderItemDto
{
    [Range(1, int.MaxValue, ErrorMessage = "BookId must be a positive number.")]
    public int BookId { get; set; }

    [Range(1, 1000, ErrorMessage = "Quantity must be between 1 and 1000.")]
    public int Quantity { get; set; }
}

/// <summary>
/// The JSON body accepted by POST /api/orders.
/// There is no total, status or date: the server sets those.
/// </summary>
public class CreateOrderDto
{
    [Required]
    [StringLength(150)]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [MinLength(1, ErrorMessage = "An order must contain at least one item.")]
    [MaxLength(50, ErrorMessage = "An order can contain at most 50 different books.")]
    public List<CreateOrderItemDto> Items { get; set; } = new();
}
