namespace DVN.EOS.Web.Api.Models;

public record ApiResponse<T>(
    bool Success,
    T? Data,
    ApiError? Error,
    ApiMeta Meta)
{
    public static ApiResponse<T> Ok(T data) =>
        new(true, data, null, ApiMeta.Now());

    public static ApiResponse<T> Fail(string code, string message, IEnumerable<ApiFieldError>? details = null) =>
        new(false, default, new ApiError(code, message, details?.ToList()), ApiMeta.Now());
}

public record ApiResponse(bool Success, ApiError? Error, ApiMeta Meta)
{
    public static ApiResponse Ok() => new(true, null, ApiMeta.Now());
    public static ApiResponse Fail(string code, string message) =>
        new(false, new ApiError(code, message, null), ApiMeta.Now());
}

public record ApiError(string Code, string Message, List<ApiFieldError>? Details);

public record ApiFieldError(string Field, string Message);

public record ApiMeta(string RequestId, DateTimeOffset Timestamp)
{
    public static ApiMeta Now() => new(Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow);
}

public record PagedApiResponse<T>(
    bool Success,
    IReadOnlyList<T>? Data,
    PaginationMeta? Pagination,
    ApiError? Error,
    ApiMeta Meta)
{
    public static PagedApiResponse<T> Ok(IReadOnlyList<T> data, PaginationMeta pagination) =>
        new(true, data, pagination, null, ApiMeta.Now());

    public static PagedApiResponse<T> Fail(string code, string message) =>
        new(false, null, null, new ApiError(code, message, null), ApiMeta.Now());
}

public record PaginationMeta(int Page, int PageSize, int TotalRecords, int TotalPages, bool HasNextPage, bool HasPreviousPage);
