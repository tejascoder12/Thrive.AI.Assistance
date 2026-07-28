using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/reminder")]
    [Authorize]
    public class ReminderController : BaseApiController
    {
        private readonly IReminderService _reminder;
        public ReminderController(IReminderService reminder) { _reminder = reminder; }

        [HttpPost]
        public async Task<ActionResult<ReminderResponseDto>> Create(ReminderCreateDto dto)
            => Ok(await _reminder.CreateAsync(CurrentUserId, dto));

        [HttpPut("{id:int}")]
        public async Task<ActionResult<ReminderResponseDto>> Update(int id, ReminderUpdateDto dto)
            => Ok(await _reminder.UpdateAsync(CurrentUserId, id, dto));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _reminder.DeleteAsync(CurrentUserId, id);
            return NoContent();
        }

        [HttpGet]
        public async Task<ActionResult<List<ReminderResponseDto>>> GetAll()
            => Ok(await _reminder.GetAllAsync(CurrentUserId));

        [HttpGet("pending")]
        public async Task<ActionResult<List<ReminderResponseDto>>> Pending()
            => Ok(await _reminder.GetPendingAsync(CurrentUserId));

        [HttpPost("trigger")]
        public async Task<ActionResult<List<ReminderResponseDto>>> TriggerDue()
            => Ok(await _reminder.TriggerDueAsync(CurrentUserId));

        [HttpPost("trigger/{id:int}")]
        public async Task<ActionResult<ReminderResponseDto>> Trigger(int id)
            => Ok(await _reminder.TriggerByIdAsync(CurrentUserId, id));
    }
}
