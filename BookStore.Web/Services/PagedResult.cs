namespace BookStore.Web.Services;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public record AuthorRow(int AuthorId, string? AuthorName, int BookCount);
    public record PublisherRow(int PublisherId, string? PublisherName, int BookCount);

}