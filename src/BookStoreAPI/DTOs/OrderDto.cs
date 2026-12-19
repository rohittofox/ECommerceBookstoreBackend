using BookStoreAPI.Models;

namespace BookStoreAPI.DTOs;

/// <summary>
/// One line of an order as returned by the API.
/// </summary>
public class OrderItemDto
{
    public int BookId { get; set; }

    // Looked up from the Books table so clients don't need a second request.
    public string BookTitle { get; set; } = string.Empty;

    public int Quantity { get; set; }

    // The price the customer actually paid per copy (copied from the book when the order was placed).
    public decimal UnitPrice { get; set; }

    // UnitPrice * Quantity.
    public decimal LineTotal { get; set; }
}

/// <summary>
/// An order with its items, as returned by the API.
/// Status is serialized as text ("Pending") thanks to the JSON enum converter in Program.cs.
/// </summary>
public class OrderDto
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; }
    public List<OrderItemDto> Items { get; set; } = new();
}
