using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace TaskManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TasksController : ControllerBase
    {
        [HttpGet]
        public IActionResult Get()
        {
            throw new NotImplementedException();
        }
        [HttpPost]
        public IActionResult Post()
        {
            return Ok("Task saved!");
        }
        [HttpPut]
        public IActionResult Put()
        {
            return Ok("Task updated!");
        }
        [HttpDelete]
        public IActionResult Delete()
        {
            return Ok("Task deleted!");
        }
    }
}
