using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using ShopSphere.Application.Common.Exceptions;
using ShopSphere.Application.Common.Models;
using ShopSphere.Domain.Constants;

namespace ShopSphere.API.Controllers.V1;

/// <summary>
/// Abstract base controller providing consistent API response envelopes,
/// authenticated user context, client IP extraction, and overloaded helper methods.
/// Demonstrates Abstraction, Inheritance, Encapsulation, and Compile-Time Polymorphism.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected Guid CurrentUserId
    {
        get
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (!Guid.TryParse(raw, out var id))
                throw new UnauthorizedException("Valid authenticated user identifier is required.");
            return id;
        }
    }

    protected string? CurrentUserEmail
        => User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");

    protected bool IsPrivileged
        => User.IsInRole(RoleNames.SuperAdmin)
           || User.IsInRole(RoleNames.Admin)
           || User.IsInRole(RoleNames.OrderManager);

    protected string? ClientIp
        => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>Returns a strongly typed 200 OK ActionResult&lt;ApiResponse&lt;T&gt;&gt;.</summary>
    protected ActionResult<ApiResponse<T>> OkResponse<T>(T data, string message = "Success")
        => Ok(ApiResponse<T>.Ok(data, message));

    /// <summary>Overloaded helper returning an empty 200 OK confirmation envelope.</summary>
    protected ActionResult<ApiResponse<object>> OkResponse(string message)
        => Ok(ApiResponse<object>.Ok(new { }, message));

    /// <summary>Returns a strongly typed 201 Created ActionResult&lt;ApiResponse&lt;T&gt;&gt;.</summary>
    protected ActionResult<ApiResponse<T>> CreatedResponse<T>(T data, string message = "Created successfully.")
        => StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Ok(data, message));

    /// <summary>Returns an IActionResult for binary/non-JSON file downloads (PDF, CSV, etc.).</summary>
    protected IActionResult FileDownload(byte[] content, string contentType, string fileName)
        => File(content, contentType, fileName);
}

