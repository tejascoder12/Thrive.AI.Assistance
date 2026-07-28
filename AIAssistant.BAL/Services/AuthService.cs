using AIAssistant.BAL.DTOs;
using AIAssistant.BAL.Helpers;
using AIAssistant.DAL.Model;
using AIAssistant.DAL.Repositories;
using Microsoft.Extensions.Options;

namespace AIAssistant.BAL.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _users;
        private readonly IRefreshTokenRepository _refreshTokens;
        private readonly ITokenService _tokens;
        private readonly JwtOptions _jwtOptions;

        public AuthService(
            IUserRepository users,
            IRefreshTokenRepository refreshTokens,
            ITokenService tokens,
            IOptions<JwtOptions> jwtOptions)
        {
            _users = users;
            _refreshTokens = refreshTokens;
            _tokens = tokens;
            _jwtOptions = jwtOptions.Value;
        }

        public async Task<TokenResponseDto> RegisterAsync(RegisterDto dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();

            if (await _users.EmailExistsAsync(email))
                throw new ServiceException(Messages.Auth.EmailAlreadyRegistered, 409);

            var user = new User
            {
                Email = email,
                FullName = dto.FullName.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                WeightKg = dto.WeightKg,
                HeightCm = dto.HeightCm,
                Age = dto.Age,
                Gender = string.IsNullOrWhiteSpace(dto.Gender) ? null : dto.Gender.Trim().ToLowerInvariant(),
            };

            await _users.AddAsync(user);
            await _users.SaveChangesAsync();

            // Seed weight history so the trend chart has a starting point.
            if (dto.WeightKg.HasValue)
            {
                await _users.AddWeightLogAsync(user.Id, dto.WeightKg.Value);
                await _users.SaveChangesAsync();
            }

            return await IssueTokensAsync(user);
        }

        public async Task<TokenResponseDto> LoginAsync(LoginDto dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();
            var user = await _users.GetByEmailAsync(email)
                ?? throw new ServiceException(Messages.Auth.InvalidCredentials, 401);

            if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
                throw new ServiceException(Messages.Auth.InvalidCredentials, 401);

            return await IssueTokensAsync(user);
        }

        public async Task<TokenResponseDto> RefreshAsync(string refreshToken)
        {
            var existing = await _refreshTokens.GetByTokenAsync(refreshToken)
                ?? throw new ServiceException(Messages.Auth.InvalidRefreshToken, 401);

            if (!existing.IsActive)
                throw new ServiceException(Messages.Auth.RefreshTokenExpiredOrRevoked, 401);

            var user = existing.User ?? throw new ServiceException(Messages.Auth.UserNotFound, 401);

            // Rotate: revoke old, issue new
            existing.RevokedAt = DateTime.UtcNow;

            var newRefresh = _tokens.CreateRefreshToken();
            existing.ReplacedByToken = newRefresh;
            await _refreshTokens.UpdateAsync(existing);

            var (accessToken, accessExpires) = _tokens.CreateAccessToken(user);

            var newEntity = new RefreshToken
            {
                Token = newRefresh,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
            };
            await _refreshTokens.AddAsync(newEntity);
            await _refreshTokens.SaveChangesAsync();

            return new TokenResponseDto
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessExpires,
                RefreshToken = newRefresh,
                User = new UserDto { Id = user.Id, Email = user.Email, FullName = user.FullName }
            };
        }

        public async Task LogoutAsync(string refreshToken)
        {
            var existing = await _refreshTokens.GetByTokenAsync(refreshToken);
            if (existing == null || !existing.IsActive) return;

            existing.RevokedAt = DateTime.UtcNow;
            await _refreshTokens.UpdateAsync(existing);
            await _refreshTokens.SaveChangesAsync();
        }

        private async Task<TokenResponseDto> IssueTokensAsync(User user)
        {
            var (accessToken, accessExpires) = _tokens.CreateAccessToken(user);
            var refresh = _tokens.CreateRefreshToken();

            await _refreshTokens.AddAsync(new RefreshToken
            {
                Token = refresh,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
            });
            await _refreshTokens.SaveChangesAsync();

            return new TokenResponseDto
            {
                AccessToken = accessToken,
                AccessTokenExpiresAt = accessExpires,
                RefreshToken = refresh,
                User = new UserDto { Id = user.Id, Email = user.Email, FullName = user.FullName }
            };
        }
    }
}
