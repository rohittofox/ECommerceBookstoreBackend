using BookStoreAPI.Data;
using BookStoreAPI.DTOs;
using BookStoreAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStoreAPI.Services;

/// <summary>
/// All book business logic. Talks to the database through AppDbContext.
/// It knows nothing about HTTP: it returns data or results, never status codes.
/// </summary>
public class BookService : IBookService
{
    private readonly AppDbContext _context;

    // AppDbContext is supplied by dependency injection (registered in Program.cs).
    public BookService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<BookDto>> GetBooksAsync(BookQueryParameters query)
    {
        // Build the query step by step. Nothing hits the database until ToListAsync/CountAsync.
        // AsNoTracking: we only read, so EF Core doesn't need to track changes (faster).
        IQueryable<Book> books = _context.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            // Contains becomes SQL "LIKE '%text%'". SQL Server's default collation is case-insensitive.
            books = books.Where(b => b.Title.Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var category = query.Category.Trim();
            books = books.Where(b => b.Category == category);
        }

        // Count BEFORE paging so the client knows the total number of matches.
        var totalCount = await books.CountAsync();

        // Skip/Take need a stable order, otherwise pages could overlap. Id is the tie-breaker.
        var pageOfBooks = await books
            .OrderBy(b => b.Title)
            .ThenBy(b => b.Id)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new PagedResult<BookDto>
        {
            // Map entities to DTOs in memory, after the database query has finished.
            Items = pageOfBooks.Select(ToDto).ToList(),
            PageNumber = query.PageNumber,
            PageSize = query.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize)
        };
    }

    public async Task<BookDto?> GetBookByIdAsync(int id)
    {
        var book = await _context.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        return book is null ? null : ToDto(book);
    }

    public async Task<BookDto> CreateBookAsync(CreateBookDto dto)
    {
        var book = new Book
        {
            Title = dto.Title.Trim(),
            Author = dto.Author.Trim(),
            Description = dto.Description?.Trim(),
            Price = dto.Price,
            Stock = dto.Stock,
            Category = dto.Category.Trim()
        };

        _context.Books.Add(book);
        await _context.SaveChangesAsync(); // INSERT happens here; book.Id is filled in afterwards.

        return ToDto(book);
    }

    public async Task<bool> UpdateBookAsync(int id, UpdateBookDto dto)
    {
        // Tracking is ON here (no AsNoTracking) so EF Core detects what we change.
        var book = await _context.Books.FindAsync(id);
        if (book is null)
        {
            return false;
        }

        book.Title = dto.Title.Trim();
        book.Author = dto.Author.Trim();
        book.Description = dto.Description?.Trim();
        book.Price = dto.Price;
        book.Stock = dto.Stock;
        book.Category = dto.Category.Trim();

        await _context.SaveChangesAsync(); // UPDATE happens here.
        return true;
    }

    public async Task<DeleteBookResult> DeleteBookAsync(int id)
    {
        var book = await _context.Books.FindAsync(id);
        if (book is null)
        {
            return DeleteBookResult.NotFound;
        }

        // Business rule: a book that appears in any order must be kept for order history.
        var hasOrders = await _context.OrderItems.AnyAsync(i => i.BookId == id);
        if (hasOrders)
        {
            return DeleteBookResult.HasOrders;
        }

        _context.Books.Remove(book);
        await _context.SaveChangesAsync(); // DELETE happens here.
        return DeleteBookResult.Deleted;
    }

    // Entity -> DTO mapping in one place.
    private static BookDto ToDto(Book book) => new()
    {
        Id = book.Id,
        Title = book.Title,
        Author = book.Author,
        Description = book.Description,
        Price = book.Price,
        Stock = book.Stock,
        Category = book.Category
    };
}
