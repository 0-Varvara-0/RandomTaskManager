using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RandomTaskManager.Data;
using RandomTaskManager.DTOs;
using RandomTaskManager.Models.Entities;
using System.Security.Claims;

namespace RandomTaskManager.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FeedController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public FeedController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // Получить идентификатор текущего пользователя из токена
        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                throw new UnauthorizedAccessException("Не удалось определить пользователя из токена.");
            }
            return userId;
        }

        /// <summary>
        /// Получить ленту всех постов (сначала новые)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetFeed()
        {
            int currentUserId = GetCurrentUserId();

            // Получаем все посты с авторами, лайками и комментариями, включая авторов комментариев
            var posts = await _db.Posts.Include(p => p.User).Include(p => p.Likes).Include(p => p.Comments).ThenInclude(c => c.User).OrderByDescending(p => p.CreatedAt).AsNoTracking().ToListAsync();

            // Формируем DTO для ответа
            var result = posts.Select(p => new PostResponseDto
            {
                Id = p.Id,
                AuthorId = p.UserId,
                AuthorUsername = p.User.Username,
                AuthorAvatarUrl = p.User.AvatarUrl,
                Description = p.Description,
                ImageUrl = p.ImageUrl,
                CreatedAt = p.CreatedAt,
                LikesCount = p.Likes.Count,
                IsLikedByMe = p.Likes.Any(l => l.UserId == currentUserId),
                IsMyPost = p.UserId == currentUserId,
                Comments = p.Comments.OrderBy(c => c.CreatedAt).Select(c => new PostCommentDto
                    {
                        Id = c.Id,
                        AuthorUsername = c.User.Username,
                        AuthorAvatarUrl = c.User.AvatarUrl,
                        Text = c.Text,
                        CreatedAt = c.CreatedAt,
                        CanDelete = c.UserId == currentUserId || p.UserId == currentUserId
                    })
                    .ToList()
            }).ToList();

            return Ok(result);
        }

        /// <summary>
        /// Опубликовать новый пост (фото и/или описание)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreatePost([FromForm] string? description, IFormFile? file)
        {
            int userId = GetCurrentUserId();
            var trimmedDescription = description?.Trim() ?? string.Empty;

            // Проверяем, что есть хотя бы описание или фото
            if (string.IsNullOrWhiteSpace(trimmedDescription) && (file == null || file.Length == 0))
            {
                return BadRequest(new { message = "Добавьте описание или прикрепите фото." });
            }

            string? imageUrl = null;

            // Если прикреплено фото, сохраняем его на диск и формируем URL
            if (file != null && file.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                {
                    return BadRequest(new { message = "Допустимы только изображения (jpg, png, webp)." });
                }

                // Создаем директорию для хранения фото, если её нет
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var postsDir = Path.Combine(webRoot, "posts");
                Directory.CreateDirectory(postsDir);

                // Генерируем уникальное имя файла
                var fileName = $"post_{userId}_{Guid.NewGuid():N}{extension}";
                var filePath = Path.Combine(postsDir, fileName);

                // Сохраняем файл на диск
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                imageUrl = $"/posts/{fileName}";
            }

            // Создаем новый пост и сохраняем его в базе данных
            var post = new Post
            {
                UserId = userId,
                Description = trimmedDescription,
                ImageUrl = imageUrl,
                CreatedAt = DateTime.UtcNow
            };

            _db.Posts.Add(post);
            await _db.SaveChangesAsync();

            // Получаем данные автора для формирования ответа
            var author = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == userId);

            return Ok(new PostResponseDto
            {
                Id = post.Id,
                AuthorId = author.Id,
                AuthorUsername = author.Username,
                AuthorAvatarUrl = author.AvatarUrl,
                Description = post.Description,
                ImageUrl = post.ImageUrl,
                CreatedAt = post.CreatedAt,
                LikesCount = 0,
                IsLikedByMe = false,
                IsMyPost = true,
                Comments = new List<PostCommentDto>()
            });
        }

        /// <summary>
        /// Удалить свой пост (вместе с картинкой, лайками и комментариями)
        /// </summary>
        [HttpDelete("{postId}")]
        public async Task<IActionResult> DeletePost(int postId)
        {
            int userId = GetCurrentUserId();

            var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post == null)
                return NotFound(new { message = "Пост не найден." });

            if (post.UserId != userId)
                return Forbid();

            // Удаляем файл фото с диска, если он был прикреплён
            if (!string.IsNullOrEmpty(post.ImageUrl))
            {
                // Формируем полный путь к файлу на диске
                var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                var relativePath = post.ImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var fullPath = Path.Combine(webRoot, relativePath);
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }

            _db.Posts.Remove(post);
            await _db.SaveChangesAsync();

            return Ok(new { message = "Пост удалён." });
        }

        /// <summary>
        /// Поставить или убрать лайк (toggle)
        /// </summary>
        [HttpPost("{postId}/like")]
        public async Task<IActionResult> ToggleLike(int postId)
        {
            int userId = GetCurrentUserId();

            // Проверяем, существует ли пост
            var postExists = await _db.Posts.AnyAsync(p => p.Id == postId);
            if (!postExists)
                return NotFound(new { message = "Пост не найден." });

            // Проверяем, есть ли уже лайк от текущего пользователя на этом посте
            var existingLike = await _db.PostLikes.FirstOrDefaultAsync(l => l.PostId == postId && l.UserId == userId);

            bool isLiked;

            // Если лайк уже есть, удаляем его, иначе добавляем новый лайк
            if (existingLike != null)
            {
                _db.PostLikes.Remove(existingLike);
                isLiked = false;
            }
            else
            {
                _db.PostLikes.Add(new PostLike
                {
                    PostId = postId,
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow
                });
                isLiked = true;
            }

            await _db.SaveChangesAsync();

            int likesCount = await _db.PostLikes.CountAsync(l => l.PostId == postId);
            return Ok(new { isLiked, likesCount });
        }

        /// <summary>
        /// Добавить комментарий к посту
        /// </summary>
        [HttpPost("{postId}/comments")]
        public async Task<IActionResult> AddComment(int postId, [FromBody] CreateCommentRequestDto request)
        {
            int userId = GetCurrentUserId();

            if (string.IsNullOrWhiteSpace(request.Text))
                return BadRequest(new { message = "Комментарий не может быть пустым." });

            var postExists = await _db.Posts.AnyAsync(p => p.Id == postId);
            if (!postExists)
                return NotFound(new { message = "Пост не найден." });

            var comment = new PostComment
            {
                PostId = postId,
                UserId = userId,
                Text = request.Text.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _db.PostComments.Add(comment);
            await _db.SaveChangesAsync();

            var author = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == userId);

            return Ok(new PostCommentDto
            {
                Id = comment.Id,
                AuthorUsername = author.Username,
                AuthorAvatarUrl = author.AvatarUrl,
                Text = comment.Text,
                CreatedAt = comment.CreatedAt,
                CanDelete = true
            });
        }

        /// <summary>
        /// Удалить свой комментарий (или любой комментарий под своим постом)
        /// </summary>
        [HttpDelete("comments/{commentId}")]
        public async Task<IActionResult> DeleteComment(int commentId)
        {
            int userId = GetCurrentUserId();

            // Получаем комментарий вместе с постом, чтобы проверить права на удаление
            var comment = await _db.PostComments.Include(c => c.Post).FirstOrDefaultAsync(c => c.Id == commentId);

            if (comment == null)
                return NotFound(new { message = "Комментарий не найден." });

            if (comment.UserId != userId && comment.Post.UserId != userId)
                return Forbid();

            _db.PostComments.Remove(comment);
            await _db.SaveChangesAsync();

            return Ok(new { message = "Комментарий удалён." });
        }
    }
}