using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using AIAssistant.BAL.Services.Nudges;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/notification")]
    [Authorize]
    public class NotificationController : BaseApiController
    {
        private readonly INotificationService _svc;
        private readonly SmartNudgeService _nudges;
        private readonly INotificationActionService _actions;
        public NotificationController(INotificationService svc, SmartNudgeService nudges, INotificationActionService actions)
        {
            _svc = svc;
            _nudges = nudges;
            _actions = actions;
        }

        [HttpGet]
        public async Task<ActionResult<List<NotificationDto>>> GetAll([FromQuery] bool unreadOnly = false)
            => Ok(await _svc.GetAllAsync(CurrentUserId, unreadOnly));

        [HttpGet("unread-count")]
        public async Task<ActionResult<int>> UnreadCount()
            => Ok(new { count = await _svc.GetUnreadCountAsync(CurrentUserId) });

        [HttpPost("{id:int}/read")]
        public async Task<IActionResult> MarkRead(int id)
        {
            await _svc.MarkReadAsync(CurrentUserId, id);
            return NoContent();
        }

        [HttpPost("read-all")]
        public async Task<IActionResult> MarkAllRead()
        {
            await _svc.MarkAllReadAsync(CurrentUserId);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _svc.DeleteAsync(CurrentUserId, id);
            return NoContent();
        }

        [HttpPost("device-token")]
        public async Task<IActionResult> RegisterToken(DeviceTokenRegisterDto dto)
        {
            await _svc.RegisterDeviceTokenAsync(CurrentUserId, dto);
            return NoContent();
        }

        [HttpDelete("device-token")]
        public async Task<IActionResult> UnregisterToken([FromBody] DeviceTokenUnregisterDto dto)
        {
            await _svc.UnregisterDeviceTokenAsync(CurrentUserId, dto.Token);
            return NoContent();
        }

        // Diagnostic: tells you whether FCM is configured server-side AND whether
        // your phone has actually registered a token. Use to debug "why aren't
        // my reminders pushing?".
        [HttpGet("diagnostics")]
        public async Task<ActionResult<PushDiagnosticsDto>> Diagnostics(CancellationToken ct)
            => Ok(await _svc.GetDiagnosticsAsync(CurrentUserId, ct));

        // Sends an immediate push to all device tokens of the current user, so
        // you don't have to wait 60s for the reminder poller to confirm push works.
        [HttpPost("test-push")]
        public async Task<ActionResult<PushTestResultDto>> TestPush(CancellationToken ct)
            => Ok(await _svc.SendTestPushAsync(CurrentUserId, ct));

        // Reply made directly from a push notification's action buttons
        // (Done / Yes / No / Snooze). The system reacts: completes or snoozes
        // the reminder, or feeds the nudge dismiss-streak.
        [HttpPost("{id:int}/action")]
        public async Task<ActionResult<NotificationActionResultDto>> Action(int id, [FromBody] NotificationActionDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.Action)) return BadRequest();
            return Ok(await _actions.HandleAsync(CurrentUserId, id, dto, ct));
        }

        // Called by the client when the user dismisses or taps a smart nudge.
        // Drives the "back off after 3 dismisses" rule. Response values:
        // "dismissed" or "tapped".
        [HttpPost("nudge-response")]
        public async Task<IActionResult> NudgeResponse([FromBody] NudgeResponseDto dto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(dto.NudgeKind) || string.IsNullOrWhiteSpace(dto.Response))
                return BadRequest();
            await _nudges.RecordResponseAsync(CurrentUserId, dto.NudgeKind, dto.Response, ct);
            return NoContent();
        }

        // Manually trigger the smart-nudge evaluator for the current user — handy
        // for debugging "why didn't I get a nudge?" without waiting 5 min.
        [HttpPost("evaluate-nudges")]
        public async Task<IActionResult> EvaluateNudges(CancellationToken ct)
        {
            var fired = await _nudges.EvaluateUserAsync(CurrentUserId, ct);
            return Ok(new { fired });
        }
    }

    public class NudgeResponseDto
    {
        public string NudgeKind { get; set; } = string.Empty;
        public string Response { get; set; } = string.Empty; // dismissed | tapped
    }
}
