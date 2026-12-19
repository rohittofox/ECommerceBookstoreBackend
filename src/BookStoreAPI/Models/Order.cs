using System.ComponentModel.DataAnnotations;

namespace BookStoreAPI.Models;

/// <summary>
/// The possible states of an order. Stored in the database as text
/// (e.g. "Pending") so the data is readable in SQL Server.
/// </summary>
public enum OrderStatus
{
    Pending,
    Paid,
    Shipped,
    Delivered,
    Cancelled
}

/// <summary>
/// A customer order. Maps to the "Orders" table.
/// </summary>
public class Order
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string CustomerName { get; set; } = string.Empty;

    // Set by the server when the order is created (UTC).
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    // Calculated by the server from the order items. Precision (12,2) is configured in AppDbContext.
    public decimal TotalAmount { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    // Navigation property: the lines (books + quantities) in this order.
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
