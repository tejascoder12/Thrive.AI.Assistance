using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/gamification")]
    [Authorize]
    public class GamificationController : BaseApiController
    {
        private readonly IGamificationService _game;
        public GamificationController(IGamificationService game) { _game = game; }

        /// <summary>Streaks, achievements, XP and level for the current user.</summary>
        [HttpGet]
        public async Task<ActionResult<GamificationDto>> Get(CancellationToken ct)
            => Ok(await _game.GetAsync(CurrentUserId, ct));
    }
}
