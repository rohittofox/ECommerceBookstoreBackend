using BookStoreAPI.DTOs;
using BookStoreAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookStoreAPI.Controllers;

/// <summary>
/// HTTP endpoints for books. This class only translates between HTTP and the service:
/// it contains no business rules and never touches the database directly.
/// </summary>
[ApiController] // enables automatic 400 responses when DTO validation fails
[Route("api/[controller]")] // => /api/books
public class BooksController : ControllerBase
{
    private readonly IBookService _bookService;

    // IBookService is supplied by dependency injection (registered in Program.cs).
    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }

    // GET /api/books?search=&category=&pageNumber=1&pageSize=10
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BookDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<BookDto>>> GetBooks([FromQuery] BookQueryParameters query)
    {
        var result = await _bookService.GetBooksAsync(query);
        return Ok(result);
    }

    // GET /api/books/5
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDto>> GetBook(int id)
    {
        var book = await _bookService.GetBookByIdAsync(id);
        if (book is null)
        {
            return NotFound();
        }

        return Ok(book);
    }

    // POST /api/books
    [HttpPost]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BookDto>> CreateBook(CreateBookDto dto)
    {
        var created = await _bookService.CreateBookAsync(dto);

        // 201 Created + a Location header pointing to GET /api/books/{newId}.
        return CreatedAtAction(nameof(GetBook), new { id = created.Id }, created);
    }

    // PUT /api/books/5
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateBook(int id, UpdateBookDto dto)
    {
        var updated = await _bookService.UpdateBookAsync(id, dto);
        if (!updated)
        {
            return NotFound();
        }

        return NoContent();
    }

    // DELETE /api/books/5
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteBook(int id)
    {
        var result = await _bookService.DeleteBookAsync(id);

        return result switch
        {
            DeleteBookResult.Deleted => NoContent(),
            DeleteBookResult.NotFound => NotFound(),
            DeleteBookResult.HasOrders => Problem(
                title: "Book cannot be deleted",
                detail: "This book is part of existing orders. Set its stock to 0 instead.",
                statusCode: StatusCodes.Status409Conflict),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}
