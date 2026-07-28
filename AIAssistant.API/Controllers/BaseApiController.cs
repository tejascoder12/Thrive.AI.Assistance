using System.Security.Claims;
using AIAssistant.BAL.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace AIAssistant.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public abstract class BaseApiController : ControllerBase
    {
        protected int CurrentUserId
        {
            get
            {
                var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? User.FindFirstValue("sub");
                return int.TryParse(raw, out var id)
                    ? id
                    : throw new ServiceException(Messages.Common.Unauthorized, 401);
            }
        }
    }
}
