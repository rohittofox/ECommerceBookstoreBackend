namespace BookStoreAPI.Services;

/// <summary>
/// The reasons an order operation can fail. The service reports WHAT went wrong;
/// the controller decides which HTTP status code that maps to.
/// </summary>
public enum OrderError
{
    None,
    NotFound,          // the order doesn't exist                      -> 404
    BookNotFound,      // an ordered book doesn't exist                -> 400
    InsufficientStock, // not enough copies available                  -> 409
    InvalidTransition, // the status change isn't allowed              -> 409
    DatabaseError      // an unexpected database failure (rolled back) -> 500
}

/// <summary>
/// The outcome of an operation that returns no data (status change, cancel).
/// </summary>
public class OrderResult
{
    public OrderError Error { get; init; } = OrderError.None;
    public string? Message { get; init; }
    public bool Success => Error == OrderError.None;

    public static OrderResult Ok() => new();

    public static OrderResult Fail(OrderError error, string message) =>
        new() { Error = error, Message = message };
}

/// <summary>
/// The outcome of an operation that returns data (create order).
/// </summary>
public class OrderResult<T> : OrderResult
{
    public T? Value { get; init; }

    public static OrderResult<T> Ok(T value) => new() { Value = value };

    public new static OrderResult<T> Fail(OrderError error, string message) =>
        new() { Error = error, Message = message };
}
