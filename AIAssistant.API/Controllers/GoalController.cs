using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/goal")]
    [Authorize]
    public class GoalController : BaseApiController
    {
        private readonly IGoalService _goals;
        public GoalController(IGoalService goals) { _goals = goals; }

        [HttpPost]
        public async Task<ActionResult<GoalResponseDto>> Create(GoalCreateDto dto, CancellationToken ct)
            => Ok(await _goals.CreateAsync(CurrentUserId, dto, ct));

        [HttpPut("{id:int}")]
        public async Task<ActionResult<GoalResponseDto>> Update(int id, GoalUpdateDto dto, CancellationToken ct)
            => Ok(await _goals.UpdateAsync(CurrentUserId, id, dto, ct));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _goals.DeleteAsync(CurrentUserId, id, ct);
            return NoContent();
        }

        [HttpGet]
        public async Task<ActionResult<List<GoalResponseDto>>> GetAll([FromQuery] bool activeOnly = true, CancellationToken ct = default)
            => Ok(await _goals.GetAllAsync(CurrentUserId, activeOnly, ct));

        [HttpGet("progress")]
        public async Task<ActionResult<List<GoalProgressDto>>> Progress(CancellationToken ct)
            => Ok(await _goals.GetProgressAsync(CurrentUserId, ct));
    }
}
