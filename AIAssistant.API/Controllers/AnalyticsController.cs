using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/analytics")]
    [Authorize]
    public class AnalyticsController : BaseApiController
    {
        private readonly IAnalyticsService _analytics;
        public AnalyticsController(IAnalyticsService analytics) { _analytics = analytics; }

        /// <summary>period = today | week | month | year (default week).</summary>
        [HttpGet]
        public async Task<ActionResult<AnalyticsDto>> Get([FromQuery] string period = "week", CancellationToken ct = default)
            => Ok(await _analytics.GetAsync(CurrentUserId, period, ct));
    }
}
