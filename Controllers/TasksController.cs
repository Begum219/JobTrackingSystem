using JobTracking.ApplicationNew.Features.Tasks.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace JobTrackingSystem.API.Controllers
{
    [ApiController]
    [Authorize]

    [Route("api/[controller]")]
    public class TasksController : ControllerBase
    {
        private readonly IMediator _mediator;

        public TasksController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost]
        public async Task<IActionResult> CreateTask(CreateTaskCommand command)
        {
            var taskId = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetTaskById), new { id = taskId }, taskId);
        }

        [HttpGet("{id}")]
        public IActionResult GetTaskById(int id)
        {
            // Şimdilik boş bırakabiliriz ya da ileride sorgu ekleriz
            return Ok($"Task {id} fetched.");
        }
    }
}
