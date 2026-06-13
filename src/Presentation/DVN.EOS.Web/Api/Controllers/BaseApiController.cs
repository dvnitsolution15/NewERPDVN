using DVN.EOS.SharedKernel.Application;
using DVN.EOS.Web.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DVN.EOS.Web.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected IActionResult ApiOk<T>(T data) =>
        Ok(ApiResponse<T>.Ok(data));

    protected IActionResult ApiCreated<T>(T data, string? location = null) =>
        location is not null
            ? Created(location, ApiResponse<T>.Ok(data))
            : StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Ok(data));

    protected IActionResult ApiNoContent() => NoContent();

    protected IActionResult ApiNotFound(string entity, object id) =>
        NotFound(ApiResponse<object>.Fail("NOT_FOUND", $"{entity} '{id}' was not found."));

    protected IActionResult ApiForbidden(string? message = null) =>
        StatusCode(StatusCodes.Status403Forbidden,
            ApiResponse<object>.Fail("FORBIDDEN", message ?? "You do not have permission to perform this action."));

    protected IActionResult ApiConflict(string message) =>
        Conflict(ApiResponse<object>.Fail("CONFLICT", message));

    protected IActionResult ApiBusinessError(string message) =>
        UnprocessableEntity(ApiResponse<object>.Fail("BUSINESS_RULE", message));

    protected IActionResult ApiValidationError(IEnumerable<(string Field, string Message)> errors)
    {
        var details = errors.Select(e => new ApiFieldError(e.Field, e.Message));
        return BadRequest(ApiResponse<object>.Fail("VALIDATION_ERROR",
            "One or more validation errors occurred.", details));
    }

    protected IActionResult FromResult<T>(Result<T> result)
    {
        if (result.IsSuccess) return ApiOk(result.Value);
        return result.ErrorCode switch
        {
            "NOT_FOUND" => ApiNotFound("Resource", ""),
            "FORBIDDEN" => ApiForbidden(result.Error),
            "CONFLICT" => ApiConflict(result.Error!),
            "BUSINESS_RULE" => ApiBusinessError(result.Error!),
            _ => BadRequest(ApiResponse<object>.Fail(result.ErrorCode ?? "ERROR", result.Error ?? "An error occurred."))
        };
    }

    protected IActionResult FromResult(Result result)
    {
        if (result.IsSuccess) return ApiNoContent();
        return result.ErrorCode switch
        {
            "NOT_FOUND" => ApiNotFound("Resource", ""),
            "FORBIDDEN" => ApiForbidden(result.Error),
            "CONFLICT" => ApiConflict(result.Error!),
            "BUSINESS_RULE" => ApiBusinessError(result.Error!),
            _ => BadRequest(ApiResponse<object>.Fail(result.ErrorCode ?? "ERROR", result.Error ?? "An error occurred."))
        };
    }

    protected IActionResult PagedOk<T>(PagedResult<T> pagedResult)
    {
        var pagination = new PaginationMeta(
            pagedResult.Page,
            pagedResult.PageSize,
            pagedResult.TotalRecords,
            pagedResult.TotalPages,
            pagedResult.HasNextPage,
            pagedResult.HasPreviousPage);

        return Ok(PagedApiResponse<T>.Ok(pagedResult.Items, pagination));
    }
}
