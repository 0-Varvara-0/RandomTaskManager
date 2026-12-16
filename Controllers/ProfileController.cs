using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RandomTaskManager.Services.Interfaces;
using System.Security.Claims;

namespace RandomTaskManager.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProfileController : ControllerBase
    {
        private readonly IAchievementService _achievementService;

        public ProfileController(IAchievementService achievementService)
        {
            _achievementService = achievementService;
        }

        [HttpGet]
        // Получение профиля текущего пользователя
        public async Task<IActionResult> GetMyProfile()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            var profile = await _achievementService.GetUserProfileAsync(userId);
            return Ok(profile);
        }
    }
}