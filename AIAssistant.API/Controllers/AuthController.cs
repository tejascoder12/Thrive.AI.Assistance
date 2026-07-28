using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.BAL.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [Route("api/auth")]
    public class AuthController : BaseApiController
    {
        private readonly IAuthService _auth;
        public AuthController(IAuthService auth) { _auth = auth; }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<ActionResult<TokenResponseDto>> Register(RegisterDto dto)
            => Ok(await _auth.RegisterAsync(dto));

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult<TokenResponseDto>> Login(LoginDto dto)
            => Ok(await _auth.LoginAsync(dto));

        [HttpPost("refresh-token")]
        [AllowAnonymous]
        public async Task<ActionResult<TokenResponseDto>> Refresh(RefreshRequestDto dto)
            => Ok(await _auth.RefreshAsync(dto.RefreshToken));

        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout(LogoutRequestDto dto)
        {
            await _auth.LogoutAsync(dto.RefreshToken);
            return Ok(new { message = Messages.Auth.LoggedOut });
        }
    }
}
