using Microsoft.AspNetCore.Mvc;

namespace TestProject.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class TestController : ControllerBase
    {
        private readonly ILogger<TestController> _logger;

        public TestController(ILogger<TestController> logger)
        {
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Get()
        {
            return Ok(new
            {
                message = "File Browser API is running",
                timestamp = DateTime.UtcNow,
                version = "1.0.0",
                endpoints = new
                {
                    browse = "/api/file/browse?path={path}",
                    search = "/api/file/search?query={query}&path={path}",
                    upload = "/api/file/upload",
                    download = "/api/file/download?path={path}",
                    delete = "/api/file/delete?path={path}&type={type}",
                    createFolder = "/api/file/create-folder"
                }
            });
        }

        [HttpGet("health")]
        public IActionResult HealthCheck()
        {
            return Ok(new
            {
                status = "healthy",
                timestamp = DateTime.UtcNow,
                uptime = Environment.TickCount64
            });
        }
    }
}