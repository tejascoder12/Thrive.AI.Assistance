using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/assistant")]
    [Authorize]
    public class AssistantController : BaseApiController
    {
        private readonly IAssistantService _assistant;
        public AssistantController(IAssistantService assistant) { _assistant = assistant; }

        [HttpPost("chat")]
        public async Task<ActionResult<AssistantResultDto>> Chat(AssistantChatDto dto, CancellationToken ct)
            => Ok(await _assistant.ChatAsync(CurrentUserId, dto, ct));

        [HttpGet("status")]
        [AllowAnonymous]
        public async Task<ActionResult<AssistantStatusDto>> Status(CancellationToken ct)
            => Ok(await _assistant.StatusAsync(ct));

        [HttpGet("history")]
        public async Task<ActionResult<List<AssistantMessageDto>>> History(
            [FromQuery] int limit = 50, CancellationToken ct = default)
            => Ok(await _assistant.GetHistoryAsync(CurrentUserId, limit, ct));

        [HttpDelete("history")]
        public async Task<IActionResult> ClearHistory(CancellationToken ct)
        {
            await _assistant.ClearHistoryAsync(CurrentUserId, ct);
            return NoContent();
        }
    }
}
