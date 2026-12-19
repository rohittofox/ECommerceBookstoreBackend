using System.ComponentModel.DataAnnotations;

namespace BookStoreAPI.Models;

/// <summary>
/// One line of an order: a book, how many copies, and the price at the time of purchase.
/// Maps to the "OrderItems" table (the link between Orders and Books).
/// </summary>
public class OrderItem
{
    public int Id { get; set; }

    // Foreign key to Orders.
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    // Foreign key to Books.
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    // Copy of Book.Price when the order was placed, so later price changes
    // don't alter old orders. Precision (10,2) is configured in AppDbContext.
    public decimal UnitPrice { get; set; }
}
