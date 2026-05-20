using Microsoft.AspNetCore.Mvc;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/system")]
public sealed class SystemController : ControllerBase
{
    [HttpGet("health")]
    public IActionResult GetHealth()
    {
        return Ok(new
        {
            Service = "StockManagement.API",
            Status = "Healthy",
            TimestampUtc = DateTime.UtcNow
        });
    }
}
