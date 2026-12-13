using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LeaseManager.Api.Controllers;

[ApiController]
[Route("api/info")]
[AllowAnonymous]
public class InfoController : ControllerBase
{
    private readonly IConfiguration _configuration;

    public InfoController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetInfo()
    {
        var applicationInfo = new
        {
            name = _configuration["Application:Name"],
            version = _configuration["Application:Version"],
            description = _configuration["Application:Description"],
            status = "Running",
            timestamp = DateTime.UtcNow
        };

        return Ok(applicationInfo);
    }
}