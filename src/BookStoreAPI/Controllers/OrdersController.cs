using BookStoreAPI.DTOs;
using BookStoreAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookStoreAPI.Controllers;

/// <summary>
/// HTTP endpoints for orders. Like BooksController, it only translates between HTTP and the service.
/// </summary>
[ApiController]
[Route("api/[controller]")] // => /api/orders
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    // GET /api/orders?status=Pending&pageNumber=1&pageSize=10
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<OrderDto>>> GetOrders([FromQuery] OrderQueryParameters query)
    {
        return Ok(await _orderService.GetOrdersAsync(query));
    }

    // GET /api/orders/5
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> GetOrder(int id)
    {
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order is null)
        {
            return NotFound();
        }

        return Ok(order);
    }

    // POST /api/orders
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OrderDto>> CreateOrder(CreateOrderDto dto)
    {
        var result = await _orderService.CreateOrderAsync(dto);
        if (!result.Success)
        {
            return ToErrorResponse(result);
        }

        return CreatedAtAction(nameof(GetOrder), new { id = result.Value!.Id }, result.Value);
    }

    // PATCH /api/orders/5/status   body: { "status": "Paid" }
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateOrderStatus(int id, UpdateOrderStatusDto dto)
    {
        // [Required] guarantees Status has a value by the time we get here.
        var result = await _orderService.UpdateOrderStatusAsync(id, dto.Status!.Value);
        return result.Success ? NoContent() : ToErrorResponse(result);
    }

    // DELETE /api/orders/5  => cancels the order (the row is kept for history) and restores stock.
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CancelOrder(int id)
    {
        var result = await _orderService.CancelOrderAsync(id);
        return result.Success ? NoContent() : ToErrorResponse(result);
    }

    // One place that decides which HTTP status code each business error becomes.
    private ObjectResult ToErrorResponse(OrderResult result)
    {
        var (status, title) = result.Error switch
        {
            OrderError.NotFound => (StatusCodes.Status404NotFound, "Order not found"),
            OrderError.BookNotFound => (StatusCodes.Status400BadRequest, "Book not found"),
            OrderError.InsufficientStock => (StatusCodes.Status409Conflict, "Insufficient stock"),
            OrderError.InvalidTransition => (StatusCodes.Status409Conflict, "Invalid status change"),
            _ => (StatusCodes.Status500InternalServerError, "Database error")
        };

        // Problem() uses the shared ProblemDetails factory, so the body matches every other error
        // (same "type" and "traceId" fields).
        return Problem(title: title, detail: result.Message, statusCode: status);
    }
}
