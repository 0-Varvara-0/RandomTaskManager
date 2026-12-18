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
    public class ChatController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ChatController(AppDbContext db)
        {
            _db = db;
        }

        // Метод для получения идентификатора текущего пользователя из JWT-токена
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
        /// Список всех активных диалогов текущего пользователя (входящих и исходящих)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetMyChats()
        {
            int currentUserId = GetCurrentUserId();

            // Берём все сообщения, где текущий пользователь — отправитель ИЛИ получатель
            var messages = await _db.ChatMessages.AsNoTracking().Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId).OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id).ToListAsync();

            if (messages.Count == 0)
                return Ok(new List<ChatPreviewDto>());

            // Собираем ID всех собеседников и загружаем их одним запросом
            var otherUserIds = messages.Select(m => m.SenderId == currentUserId ? m.ReceiverId : m.SenderId).Distinct().ToList();

            // Загружаем пользователей по их ID и создаём словарь для быстрого доступа
            var usersById = await _db.Users.AsNoTracking().Where(u => otherUserIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id);

            // Формируем список диалогов с последними сообщениями и количеством непрочитанных сообщений
            var chats = messages.GroupBy(m => m.SenderId == currentUserId ? m.ReceiverId : m.SenderId).Where(g => usersById.ContainsKey(g.Key)).Select(g =>
                {
                    // Берём последнее сообщение в диалоге (по дате отправки и ID для уникальности)
                    var lastMessage = g.OrderByDescending(m => m.SentAt).ThenByDescending(m => m.Id).First();

                    var otherUser = usersById[g.Key];
                    int unreadCount = g.Count(m => m.ReceiverId == currentUserId && !m.IsRead);

                    return new ChatPreviewDto
                    {
                        OtherUserId = otherUser.Id,
                        OtherUsername = otherUser.Username,
                        OtherAvatarUrl = otherUser.AvatarUrl,
                        LastMessageText = lastMessage.Text,
                        LastMessageAt = lastMessage.SentAt,
                        UnreadCount = unreadCount
                    };
                }).OrderByDescending(c => c.LastMessageAt).ToList(); // Сортируем диалоги по дате последнего сообщения (от новых к старым)

            return Ok(chats);
        }

        /// <summary>
        /// История переписки с конкретным пользователем (+ пометка входящих как прочитанных)
        /// </summary>
        [HttpGet("{otherUserId:int}")]
        public async Task<IActionResult> GetMessages(int otherUserId)
        {
            int currentUserId = GetCurrentUserId();

            // Проверяем, что пользователь не пытается получить переписку с самим собой
            var messages = await _db.ChatMessages.Where(m =>
                    (m.SenderId == currentUserId && m.ReceiverId == otherUserId) ||
                    (m.SenderId == otherUserId && m.ReceiverId == currentUserId)).OrderBy(m => m.SentAt).ToListAsync();

            // Отмечаем непрочитанные входящие сообщения как прочитанные
            var unreadIncoming = messages.Where(m => m.SenderId == otherUserId && m.ReceiverId == currentUserId && !m.IsRead).ToList();

            // Если есть непрочитанные входящие сообщения, помечаем их как прочитанные и сохраняем изменения в базе данных
            if (unreadIncoming.Count > 0)
            {
                foreach (var msg in unreadIncoming)
                {
                    msg.IsRead = true;
                }
                await _db.SaveChangesAsync();
            }

            // Формируем DTO для сообщений, чтобы вернуть клиенту
            var result = messages.Select(m => new ChatMessageDto
            {
                Id = m.Id,
                SenderId = m.SenderId,
                ReceiverId = m.ReceiverId,
                Text = m.Text,
                SentAt = m.SentAt,
                IsMine = m.SenderId == currentUserId,
                IsRead = m.IsRead
            }).ToList();

            return Ok(result);
        }

        /// <summary>
        /// Отправить сообщение пользователю
        /// </summary>
        [HttpPost("{otherUserId:int}")]
        public async Task<IActionResult> SendMessage(int otherUserId, [FromBody] SendMessageRequestDto request)
        {
            int currentUserId = GetCurrentUserId();

            if (otherUserId == currentUserId)
                return BadRequest(new { message = "Нельзя отправить сообщение самому себе." });

            if (string.IsNullOrWhiteSpace(request.Text))
                return BadRequest(new { message = "Сообщение не может быть пустым." });

            bool recipientExists = await _db.Users.AnyAsync(u => u.Id == otherUserId);
            if (!recipientExists)
                return NotFound(new { message = "Получатель не найден." });

            var message = new ChatMessage
            {
                SenderId = currentUserId,
                ReceiverId = otherUserId,
                Text = request.Text.Trim(),
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            _db.ChatMessages.Add(message);
            await _db.SaveChangesAsync();

            return Ok(new ChatMessageDto
            {
                Id = message.Id,
                SenderId = message.SenderId,
                ReceiverId = message.ReceiverId,
                Text = message.Text,
                SentAt = message.SentAt,
                IsMine = true,
                IsRead = false
            });
        }
    }
}