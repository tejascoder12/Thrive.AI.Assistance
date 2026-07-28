using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/dashboard")]
    [Authorize]
    public class DashboardController : BaseApiController
    {
        private readonly IDashboardService _dashboard;
        public DashboardController(IDashboardService dashboard) { _dashboard = dashboard; }

        [HttpGet]
        public async Task<ActionResult<DashboardDto>> Get()
            => Ok(await _dashboard.GetAsync(CurrentUserId));
    }
}
