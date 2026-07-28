using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    /// <summary>
    /// The food database. Search/browse is open to any authenticated user;
    /// create/update/delete require the "admin" role.
    /// </summary>
    [Route("api/food-catalog")]
    [Authorize]
    public class FoodCatalogController : BaseApiController
    {
        private readonly IFoodCatalogService _catalog;
        public FoodCatalogController(IFoodCatalogService catalog) { _catalog = catalog; }

        [HttpGet]
        public async Task<ActionResult<PagedResult<FoodItemDto>>> Search(
            [FromQuery] string? q, [FromQuery] string? category,
            [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
            => Ok(await _catalog.SearchAsync(q, category, page, pageSize, ct));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<FoodItemDto>> Get(int id, CancellationToken ct)
            => Ok(await _catalog.GetAsync(id, ct));

        [HttpPost]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult<FoodItemDto>> Create(FoodItemCreateDto dto, CancellationToken ct)
            => Ok(await _catalog.CreateAsync(dto, CurrentUserId, ct));

        [HttpPut("{id:int}")]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult<FoodItemDto>> Update(int id, FoodItemUpdateDto dto, CancellationToken ct)
            => Ok(await _catalog.UpdateAsync(id, dto, ct));

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "admin")]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            await _catalog.DeleteAsync(id, ct);
            return NoContent();
        }

        /// <summary>
        /// Bulk upsert foods (admin). Feed it a JSON array of items — e.g. the
        /// Indian Food Nutrition dataset mapped to {name, calories, protein,
        /// carbs, fat, fiber, servingSize, category, isJunk}.
        /// </summary>
        [HttpPost("import")]
        [Authorize(Roles = "admin")]
        public async Task<ActionResult<FoodImportResultDto>> Import([FromBody] List<FoodItemCreateDto> items, CancellationToken ct)
            => Ok(await _catalog.ImportAsync(items ?? new(), CurrentUserId, ct));
    }
}
