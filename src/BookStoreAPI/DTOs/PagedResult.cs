namespace BookStoreAPI.DTOs;

/// <summary>
/// A single page of results plus the information a client needs to build page links.
/// Generic (T) so the Orders list in Phase 3 can reuse it.
/// </summary>
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = new List<T>();
    public int PageNumber { get; set; }
    public int PageSize { get; set; }

    // Total matching rows across all pages.
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}
