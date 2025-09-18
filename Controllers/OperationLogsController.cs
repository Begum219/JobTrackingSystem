using JobTracking.ApplicationNew.DTOs;

using JobTrackingSystem.Application.Interfaces.Repositories;
using JobTrackingSystem.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace JobTrackingSystem.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OperationLogsController : ControllerBase
    {
        private readonly IOperationLogRepository _logRepository;

        public OperationLogsController(IOperationLogRepository logRepository)
        {
            _logRepository = logRepository;
        }

        [HttpPost]
        public async Task<IActionResult> AddLog([FromBody] OperationLogDto dto)
        {
            var log = new OperationLog
            {
                ActionType = dto.ActionType,
                Username = dto.Username,
                Details = dto.Details,
                Date = DateTime.UtcNow,
                UserId = dto.UserId  // DTO'dan gelen UserId burada atanıyor
            };

            await _logRepository.AddAsync(log);
            return Ok(new { message = "Log eklendi." });
        }

        [HttpGet]
        public async Task<IActionResult> GetLogs()
        {
            var logs = await _logRepository.GetAllAsync();
            return Ok(logs);
        }
    }
}
