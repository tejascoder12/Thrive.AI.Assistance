using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/profile")]
    [Authorize]
    public class ProfileController : BaseApiController
    {
        private readonly IProfileService _profile;
        public ProfileController(IProfileService profile) { _profile = profile; }

        [HttpGet]
        public async Task<ActionResult<ProfileDto>> Get(CancellationToken ct)
            => Ok(await _profile.GetAsync(CurrentUserId, ct));

        [HttpPut]
        public async Task<ActionResult<ProfileDto>> Update(ProfileUpdateDto dto, CancellationToken ct)
            => Ok(await _profile.UpdateAsync(CurrentUserId, dto, ct));
    }
}
