namespace DVN.EOS.SharedKernel.Application;

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalRecords)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalRecords / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;

    public static PagedResult<T> Empty(int page = 1, int pageSize = 25) =>
        new(Array.Empty<T>(), page, pageSize, 0);
}

public record PagedQuery(
    int Page = 1,
    int PageSize = 25,
    string? SortBy = null,
    string SortDirection = "desc",
    string? Search = null,
    string? Status = null,
    DateTimeOffset? FromDate = null,
    DateTimeOffset? ToDate = null)
{
    public int Skip => (Page - 1) * PageSize;
    public int Take => Math.Min(PageSize, 100);
}
