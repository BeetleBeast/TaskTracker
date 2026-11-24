using Microsoft.AspNetCore.Mvc;

namespace TaskTracker.Api.Controllers;

// [ApiController] turns on API behaviour (automatic validation, clear error responses).
// [Route("api/[controller]")] maps this class to /api/tasks (class name minus "Controller").
[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    // GET /api/tasks
    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(new[]
        {
            new { Id = 1, Title = "Learn APIs", Done = false }
        });
    }
}
