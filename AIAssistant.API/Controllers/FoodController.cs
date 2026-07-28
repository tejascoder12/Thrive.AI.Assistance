using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/food")]
    [Authorize]
    public class FoodController : BaseApiController
    {
        private readonly IFoodService _food;
        public FoodController(IFoodService food) { _food = food; }

        [HttpPost("log")]
        public async Task<ActionResult<FoodLogResponseDto>> Log(FoodLogCreateDto dto)
            => Ok(await _food.LogAsync(CurrentUserId, dto));

        [HttpGet("logs")]
        public async Task<ActionResult<List<FoodLogResponseDto>>> List(
            [FromQuery] DateTime? from, [FromQuery] DateTime? to)
            => Ok(await _food.GetLogsAsync(CurrentUserId, from, to));

        [HttpGet("summary")]
        public async Task<ActionResult<NutritionSummaryDto>> Summary([FromQuery] int days = 7)
            => Ok(await _food.GetSummaryAsync(CurrentUserId, days));

        [HttpGet("recommendation")]
        public async Task<ActionResult<FoodRecommendationDto>> Recommendation()
            => Ok(await _food.GetRecommendationAsync(CurrentUserId));
    }
}
