using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/health")]
    [Authorize]
    public class HealthController : BaseApiController
    {
        private readonly IHealthService _health;
        public HealthController(IHealthService health) { _health = health; }

        [HttpPost("run")]
        public async Task<ActionResult<RunResponseDto>> AddRun(RunCreateDto dto)
            => Ok(await _health.AddRunAsync(CurrentUserId, dto));

        [HttpPost("sleep")]
        public async Task<ActionResult<SleepResponseDto>> AddSleep(SleepCreateDto dto)
            => Ok(await _health.AddSleepAsync(CurrentUserId, dto));

        [HttpGet("runs")]
        public async Task<ActionResult<List<RunResponseDto>>> GetRuns(
            [FromQuery] DateTime? from, [FromQuery] DateTime? to)
            => Ok(await _health.GetRunsAsync(CurrentUserId, from, to));

        [HttpGet("sleeps")]
        public async Task<ActionResult<List<SleepResponseDto>>> GetSleeps(
            [FromQuery] DateTime? from, [FromQuery] DateTime? to)
            => Ok(await _health.GetSleepsAsync(CurrentUserId, from, to));

        [HttpGet("summary")]
        public async Task<ActionResult<HealthSummaryDto>> Summary([FromQuery] int days = 7)
            => Ok(await _health.GetSummaryAsync(CurrentUserId, days));

        [HttpGet("recommendation")]
        public async Task<ActionResult<HealthRecommendationDto>> Recommendation()
            => Ok(await _health.GetRecommendationAsync(CurrentUserId));
    }
}
