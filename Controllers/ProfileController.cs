using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RandomTaskManager.Data;
using RandomTaskManager.DTOs;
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
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public ProfileController(IAchievementService achievementService, AppDbContext db, IWebHostEnvironment env)
        {
            _achievementService = achievementService;
            _db = db;
            _env = env;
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

        [HttpPost("avatar")]
        // Загрузка нового аватара пользователя
        public async Task<IActionResult> UploadAvatar(IFormFile file)
        {
            // Получаем идентификатор текущего пользователя из JWT-токена
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized();

            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Файл не выбран." });

            // Проверяем расширение файла
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                return BadRequest(new { message = "Допустимы только изображения (jpg, png, webp)." });

            // Находим пользователя в базе данных
            var user = await _db.Users.FindAsync(userId);
            if (user == null)
                return NotFound();

            // Создаем директорию для аватаров, если она не существует
            var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var avatarsDir = Path.Combine(webRoot, "avatars");
            Directory.CreateDirectory(avatarsDir);

            // Генерируем уникальное имя файла и сохраняем его
            var fileName = $"user_{userId}_{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(avatarsDir, fileName);

            // Сохраняем файл на сервере
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Обновляем URL аватара пользователя в базе данных
            user.AvatarUrl = $"/avatars/{fileName}";
            await _db.SaveChangesAsync();

            return Ok(new { avatarUrl = user.AvatarUrl });
        }

        [HttpPut("username")]
        // Смена имени пользователя (никнейма)
        public async Task<IActionResult> UpdateUsername([FromBody] UpdateUsernameRequest request)
        {
            // Получаем идентификатор текущего пользователя из JWT-токена
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized();

            // Проверяем, что новое имя пользователя не пустое и имеет минимум 2 символа
            if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Trim().Length < 2)
                return BadRequest(new { message = "Имя должно содержать минимум 2 символа." });

            // Находим пользователя в базе данных и обновляем его имя
            var user = await _db.Users.FindAsync(userId);
            if (user == null)
                return NotFound();

            // Обновляем имя пользователя и сохраняем изменения в базе данных
            user.Username = request.Username.Trim();
            await _db.SaveChangesAsync();

            return Ok(new { username = user.Username });
        }

        [HttpGet("search")]
        // Поиск зарегистрированных пользователей по имени
        public async Task<IActionResult> SearchUsers([FromQuery] string? query)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int currentUserId))
                return Unauthorized();

            // Получаем пользователей, исключая текущего пользователя
            var usersQuery = _db.Users.AsNoTracking().Where(u => u.Id != currentUserId);

            if (!string.IsNullOrWhiteSpace(query))
            {
                // Используем ILike для поиска без учета регистра
                var trimmed = query.Trim();
                usersQuery = usersQuery.Where(u => EF.Functions.ILike(u.Username, $"%{trimmed}%"));
            }

            // Ограничиваем количество результатов поиска до 50 пользователей
            var users = await usersQuery.OrderBy(u => u.Username).Take(50).Select(u => new UserSearchItemDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    AvatarUrl = u.AvatarUrl,
                    CompletedTasksCount = _db.Tasks.Count(t =>
                        t.UserId == u.Id &&
                        t.Status == RandomTaskManager.Models.Enums.TaskStatus.Completed)
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpGet("{userId:int}")]
        // Просмотр профиля другого пользователя (email скрывается)
        public async Task<IActionResult> GetUserProfileById(int userId)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int currentUserId))
                return Unauthorized();

            try
            {
                // Получаем профиль пользователя по его идентификатор
                var profile = await _achievementService.GetUserProfileAsync(userId);
                if (userId != currentUserId)
                {
                    profile.Email = string.Empty;
                }
                return Ok(profile);
            }
            catch (InvalidOperationException)
            {
                return NotFound(new { message = "Пользователь не найден." });
            }
        }
    }

    // DTO для запроса на смену имени пользователя
    public class UpdateUsernameRequest
    {
        public string Username { get; set; } = string.Empty;
    }
}