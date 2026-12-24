using Asp.Versioning;
using EventMngt.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;

namespace EventMngt.Api.Controllers;

/// <summary>
/// Base for every endpoint: versioned route (api/v1/...), JSON envelope, and the project's delete rule:
/// there is no HTTP DELETE anywhere. A "delete" is POST .../{id}/delete and only sets IsActiveStatus = false.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Produces("application/json")]
[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<ApiResponse<T>> Success<T>(T data, string? message = null) =>
        Ok(new ApiResponse<T> { Success = true, Data = data, Message = message, TraceId = HttpContext.TraceIdentifier });

    protected ActionResult<ApiResponse<T>> CreatedData<T>(T data, string? message = null) =>
        StatusCode(StatusCodes.Status201Created, new ApiResponse<T> { Success = true, Data = data, Message = message, TraceId = HttpContext.TraceIdentifier });

    protected ActionResult<ApiResponse<object>> Done(string message) =>
        Ok(new ApiResponse<object> { Success = true, Message = message, TraceId = HttpContext.TraceIdentifier });

    protected const string Deleted = "Deleted. The record was deactivated and can be restored by an administrator.";
    protected const string Restored = "Restored.";
}
