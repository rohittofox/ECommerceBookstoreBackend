using System.Data.Common;
using System.Linq.Expressions;
using BookStoreAPI.Data;
using BookStoreAPI.DTOs;
using BookStoreAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStoreAPI.Services;

/// <summary>
/// All order business logic. It knows nothing about HTTP: it returns data or an OrderResult.
/// </summary>
public class OrderService : IOrderService
{
    // The order lifecycle. A status can only move to one of the statuses listed for it.
    // Shipped and Delivered orders can't be cancelled because "Cancelled" isn't in their lists.
    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = [OrderStatus.Paid, OrderStatus.Cancelled],
        [OrderStatus.Paid] = [OrderStatus.Shipped, OrderStatus.Cancelled],
        [OrderStatus.Shipped] = [OrderStatus.Delivered],
        [OrderStatus.Delivered] = [],
        [OrderStatus.Cancelled] = []
    };

    // Entity -> DTO mapping written as an expression so EF Core can translate it to SQL
    // and fetch only the needed columns (including the book title) in one query.
    private static readonly Expression<Func<Order, OrderDto>> ToDtoExpression = o => new OrderDto
    {
        Id = o.Id,
        CustomerName = o.CustomerName,
        OrderDate = o.OrderDate,
        TotalAmount = o.TotalAmount,
        Status = o.Status,
        Items = o.OrderItems
            .OrderBy(i => i.Id)
            .Select(i => new OrderItemDto
            {
                BookId = i.BookId,
                BookTitle = i.Book.Title,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                LineTotal = i.UnitPrice * i.Quantity
            })
            .ToList()
    };

    private readonly AppDbContext _context;
    private readonly ILogger<OrderService> _logger;

    public OrderService(AppDbContext context, ILogger<OrderService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PagedResult<OrderDto>> GetOrdersAsync(OrderQueryParameters query)
    {
        IQueryable<Order> orders = _context.Orders.AsNoTracking();

        if (query.Status.HasValue)
        {
            var status = query.Status.Value;
            orders = orders.Where(o => o.Status == status);
        }

        var totalCount = await orders.CountAsync();

        // Newest orders first; Id is the tie-breaker so paging is stable.
        var items = await orders
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ToDtoExpression)
            .ToListAsync();

        return new PagedResult<OrderDto>
        {
            Items = items,
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
        };
    }

    public async Task<OrderDto?> GetOrderByIdAsync(int id)
    {
        return await _context.Orders
            .AsNoTracking()
            .Where(o => o.Id == id)
            .Select(ToDtoExpression)
            .FirstOrDefaultAsync();
    }

    public async Task<OrderResult<OrderDto>> CreateOrderAsync(CreateOrderDto dto)
    {
        // If the same book appears twice in the request, merge the lines into one
        // so the stock check and the stored order items are correct.
        // Sorting by BookId means every order locks books in the same sequence, so two
        // concurrent orders can't deadlock by locking the same books in opposite order.
        var requested = dto.Items
            .GroupBy(i => i.BookId)
            .Select(g => (BookId: g.Key, Quantity: g.Sum(i => i.Quantity)))
            .OrderBy(r => r.BookId)
            .ToList();
        var bookIds = requested.Select(r => r.BookId).ToList();

        int newOrderId;

        try
        {
            // Everything below succeeds together or is rolled back together.
            // If we return early or throw before CommitAsync, disposing the transaction rolls it back.
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // 1. Do all the requested books exist?
            var books = await _context.Books
                .AsNoTracking()
                .Where(b => bookIds.Contains(b.Id))
                .ToDictionaryAsync(b => b.Id);

            var missingIds = bookIds.Where(id => !books.ContainsKey(id)).ToList();
            if (missingIds.Count > 0)
            {
                return OrderResult<OrderDto>.Fail(OrderError.BookNotFound,
                    $"Book(s) not found: {string.Join(", ", missingIds)}.");
            }

            // 2. Friendly pre-check: tell the client exactly which books are short.
            var shortages = requested
                .Where(r => books[r.BookId].Stock < r.Quantity)
                .Select(r => $"'{books[r.BookId].Title}' (requested {r.Quantity}, available {books[r.BookId].Stock})")
                .ToList();
            if (shortages.Count > 0)
            {
                return OrderResult<OrderDto>.Fail(OrderError.InsufficientStock,
                    $"Insufficient stock for: {string.Join("; ", shortages)}.");
            }

            // 3. Reduce stock with ONE atomic UPDATE per book:
            //      UPDATE Books SET Stock = Stock - @qty WHERE Id = @id AND Stock >= @qty
            //    The "Stock >= @qty" condition is checked by SQL Server at the moment of the update,
            //    so two customers buying the last copy at the same time can never both succeed.
            foreach (var (bookId, quantity) in requested)
            {
                var rowsUpdated = await _context.Books
                    .Where(b => b.Id == bookId && b.Stock >= quantity)
                    .ExecuteUpdateAsync(s => s.SetProperty(b => b.Stock, b => b.Stock - quantity));

                if (rowsUpdated == 0)
                {
                    return OrderResult<OrderDto>.Fail(OrderError.InsufficientStock,
                        $"Insufficient stock for '{books[bookId].Title}'. Another order may have just bought the remaining copies.");
                }
            }

            // 4. Build the order. The price comes from the database, never from the client,
            //    and is copied into each item so later price changes don't alter this order.
            var order = new Order
            {
                CustomerName = dto.CustomerName.Trim(),
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                OrderItems = requested.Select(r => new OrderItem
                {
                    BookId = r.BookId,
                    Quantity = r.Quantity,
                    UnitPrice = books[r.BookId].Price
                }).ToList()
            };
            order.TotalAmount = order.OrderItems.Sum(i => i.UnitPrice * i.Quantity);

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();   // INSERT Orders + OrderItems
            await transaction.CommitAsync();     // make stock changes and the order permanent together

            newOrderId = order.Id;
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException)
        {
            _logger.LogError(ex, "Database error while creating an order.");
            return OrderResult<OrderDto>.Fail(OrderError.DatabaseError,
                "The order could not be saved because of a database error. No changes were made.");
        }

        // Read the saved order back so the response shows exactly what is stored in the database.
        var created = await GetOrderByIdAsync(newOrderId);
        return OrderResult<OrderDto>.Ok(created!);
    }

    public Task<OrderResult> UpdateOrderStatusAsync(int id, OrderStatus newStatus)
        => ChangeStatusAsync(id, newStatus);

    // Cancelling is "change status to Cancelled", so it shares all the rules (and the stock restore)
    // with PATCH /status. The order row is kept for history; it is not deleted.
    public Task<OrderResult> CancelOrderAsync(int id)
        => ChangeStatusAsync(id, OrderStatus.Cancelled);

    private async Task<OrderResult> ChangeStatusAsync(int orderId, OrderStatus newStatus)
    {
        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var order = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Id == orderId)
                .Select(o => new
                {
                    o.Status,
                    Items = o.OrderItems.Select(i => new { i.BookId, i.Quantity }).ToList()
                })
                .FirstOrDefaultAsync();

            if (order is null)
            {
                return OrderResult.Fail(OrderError.NotFound, $"Order {orderId} was not found.");
            }

            // Is this transition allowed? This is also what stops repeated cancellation:
            // a Cancelled order has no allowed next statuses.
            if (!AllowedTransitions[order.Status].Contains(newStatus))
            {
                var allowed = AllowedTransitions[order.Status];
                var allowedText = allowed.Length == 0
                    ? "none (it is a final status)"
                    : string.Join(", ", allowed);
                return OrderResult.Fail(OrderError.InvalidTransition,
                    $"Cannot change order {orderId} from {order.Status} to {newStatus}. Allowed next statuses: {allowedText}.");
            }

            // Guarded update: only changes the row if the status is STILL what we just read.
            //   UPDATE Orders SET Status = @new WHERE Id = @id AND Status = @current
            // If a second request cancelled the order in the meantime, 0 rows match and we stop,
            // so stock can never be restored twice.
            var currentStatus = order.Status;
            var rowsUpdated = await _context.Orders
                .Where(o => o.Id == orderId && o.Status == currentStatus)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, newStatus));

            if (rowsUpdated == 0)
            {
                return OrderResult.Fail(OrderError.InvalidTransition,
                    $"Order {orderId} was changed by another request. Please reload it and try again.");
            }

            // Cancelling returns every ordered book to stock.
            if (newStatus == OrderStatus.Cancelled)
            {
                foreach (var item in order.Items)
                {
                    await _context.Books
                        .Where(b => b.Id == item.BookId)
                        .ExecuteUpdateAsync(s => s.SetProperty(b => b.Stock, b => b.Stock + item.Quantity));
                }
            }

            await transaction.CommitAsync();
            return OrderResult.Ok();
        }
        catch (Exception ex) when (ex is DbUpdateException or DbException)
        {
            _logger.LogError(ex, "Database error while changing the status of order {OrderId}.", orderId);
            return OrderResult.Fail(OrderError.DatabaseError,
                "The order could not be updated because of a database error. No changes were made.");
        }
    }
}
