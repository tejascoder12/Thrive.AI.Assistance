using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/reports/weekly")]
    [Authorize]
    public class WeeklyReportController : BaseApiController
    {
        private readonly IWeeklyReportService _reports;
        public WeeklyReportController(IWeeklyReportService reports) { _reports = reports; }

        [HttpGet("latest")]
        public async Task<ActionResult<WeeklyReportDto?>> Latest(CancellationToken ct)
        {
            var report = await _reports.GetLatestAsync(CurrentUserId, ct);
            return report == null ? NoContent() : Ok(report);
        }

        [HttpGet]
        public async Task<ActionResult<List<WeeklyReportListItemDto>>> List([FromQuery] int limit = 12, CancellationToken ct = default)
            => Ok(await _reports.ListAsync(CurrentUserId, limit, ct));

        /// <summary>Manually (re)generate the current week's report.</summary>
        [HttpPost("generate")]
        public async Task<ActionResult<WeeklyReportDto>> Generate([FromQuery] bool force = false, CancellationToken ct = default)
            => Ok(await _reports.GenerateAsync(CurrentUserId, force, ct));
    }
}
