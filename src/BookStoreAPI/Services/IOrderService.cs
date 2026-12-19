using BookStoreAPI.DTOs;
using BookStoreAPI.Models;

namespace BookStoreAPI.Services;

/// <summary>
/// The contract for order-related business logic.
/// </summary>
public interface IOrderService
{
    Task<PagedResult<OrderDto>> GetOrdersAsync(OrderQueryParameters query);

    // Returns null when the order doesn't exist.
    Task<OrderDto?> GetOrderByIdAsync(int id);

    // Validates books and stock, snapshots prices, reduces stock and saves the order in one transaction.
    Task<OrderResult<OrderDto>> CreateOrderAsync(CreateOrderDto dto);

    // Moves an order to a new status if the transition is allowed.
    Task<OrderResult> UpdateOrderStatusAsync(int id, OrderStatus newStatus);

    // Cancels an order and returns its books to stock.
    Task<OrderResult> CancelOrderAsync(int id);
}
