using BookStoreAPI.DTOs;

namespace BookStoreAPI.Services;

/// <summary>
/// The outcome of a delete request. The service reports WHAT happened,
/// and the controller decides which HTTP status code that means.
/// </summary>
public enum DeleteBookResult
{
    Deleted,
    NotFound,
    HasOrders
}

/// <summary>
/// The contract for book-related business logic. Controllers depend on this
/// interface (not on BookService directly), which keeps them loosely coupled
/// and easy to test.
/// </summary>
public interface IBookService
{
    Task<PagedResult<BookDto>> GetBooksAsync(BookQueryParameters query);

    // Returns null when the book doesn't exist.
    Task<BookDto?> GetBookByIdAsync(int id);

    Task<BookDto> CreateBookAsync(CreateBookDto dto);

    // Returns false when the book doesn't exist.
    Task<bool> UpdateBookAsync(int id, UpdateBookDto dto);

    Task<DeleteBookResult> DeleteBookAsync(int id);
}
