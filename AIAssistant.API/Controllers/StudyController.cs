using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/study")]
    [Authorize]
    public class StudyController : BaseApiController
    {
        private readonly IStudyService _study;
        public StudyController(IStudyService study) { _study = study; }

        [HttpPost("session")]
        public async Task<ActionResult<StudySessionResponseDto>> AddSession(StudySessionCreateDto dto)
            => Ok(await _study.AddSessionAsync(CurrentUserId, dto));

        [HttpGet("sessions")]
        public async Task<ActionResult<List<StudySessionResponseDto>>> GetSessions(
            [FromQuery] DateTime? from, [FromQuery] DateTime? to)
            => Ok(await _study.GetSessionsAsync(CurrentUserId, from, to));

        [HttpGet("analytics")]
        public async Task<ActionResult<StudyAnalyticsDto>> Analytics()
            => Ok(await _study.GetAnalyticsAsync(CurrentUserId));

        [HttpGet("recommendation")]
        public async Task<ActionResult<StudyRecommendationDto>> Recommendation()
            => Ok(await _study.GetRecommendationAsync(CurrentUserId));
    }
}
