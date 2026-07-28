using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/activity")]
    [Authorize]
    public class ActivityController : BaseApiController
    {
        private readonly IActivityService _activity;
        public ActivityController(IActivityService activity) { _activity = activity; }

        [HttpPost]
        public async Task<ActionResult<ActivityResponseDto>> Create(ActivityCreateDto dto)
            => Ok(await _activity.CreateAsync(CurrentUserId, dto));

        [HttpGet("daily")]
        public async Task<ActionResult<DailyActivityDto>> Daily([FromQuery] DateTime? date)
            => Ok(await _activity.GetDailyAsync(CurrentUserId, date));

        [HttpGet("weekly")]
        public async Task<ActionResult<WeeklyActivityDto>> Weekly([FromQuery] DateTime? weekStart)
            => Ok(await _activity.GetWeeklyAsync(CurrentUserId, weekStart));

        [HttpGet("productivity-score")]
        public async Task<ActionResult<ProductivityScoreDto>> ProductivityScore([FromQuery] DateTime? date)
            => Ok(await _activity.GetProductivityScoreAsync(CurrentUserId, date));
    }
}
