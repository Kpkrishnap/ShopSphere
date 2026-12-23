using Microsoft.AspNetCore.Mvc;
using ShopSphere.Application.Common.Models;

namespace ShopSphere.API.Controllers.V1;

[Route("api/v{version:apiVersion}/system")]
public sealed class SystemController(IHostEnvironment environment) : BaseApiController
{
    [HttpGet("status")]
    public ActionResult<ApiResponse<object>> GetStatus()
        => OkResponse<object>(new
        {
            Application = "ShopSphere API",
            Version = "1.0.0",
            Environment = environment.EnvironmentName,
            UtcNow = DateTimeOffset.UtcNow
        }, "ShopSphere API is running.");
}
