using AIAssistant.DAL.Model;

namespace AIAssistant.BAL.Services
{
    public interface ITokenService
    {
        (string token, DateTime expiresAt) CreateAccessToken(User user);
        string CreateRefreshToken();
    }
}
