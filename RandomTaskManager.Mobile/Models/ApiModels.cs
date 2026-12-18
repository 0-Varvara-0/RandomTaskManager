using System.Text.Json.Serialization;

namespace RandomTaskManager.Mobile.Models
{
    // Авторизация
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    // Регистрация
    public class RegisterRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    // Ответ на успешную авторизацию
    public class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    // Задачи
    public class GenerateTaskRequest
    {
        public int Period { get; set; } // 0 = Day, 1 = Week, 2 = Month
        public int? CategoryId { get; set; }
        public int? TagId { get; set; }
    }

    // Ответ на генерацию задачи
    public class TaskResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Period { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public string? CategoryName { get; set; }
        public List<string> Tags { get; set; } = new();
    }

    // Ответ на завершение задачи
    public class CompleteTaskResponse
    {
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("newAchievements")] // Используем атрибут для указания имени свойства в JSON
        public List<string> UnlockedAchievements { get; set; } = new();
    }

    // Профиль и достижения
    public class ProfileResponse
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public int CompletedTasksCount { get; set; }
        public int DayCompletedCount { get; set; }
        public int WeekCompletedCount { get; set; }
        public int MonthCompletedCount { get; set; }
        public int TotalMinutesSpent { get; set; }
        public string? FavoriteCategory { get; set; }
        public List<AchievementItem> Achievements { get; set; } = new();
    }

    // Достижение
    public class AchievementItem
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsUnlocked { get; set; }
    }

    // Пост в ленте
    public class PostResponse
    {
        public int Id { get; set; }
        public int AuthorId { get; set; }
        public string AuthorUsername { get; set; } = string.Empty;
        public string? AuthorAvatarUrl { get; set; }
        public string Description { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public DateTime CreatedAt { get; set; }
        public int LikesCount { get; set; }
        public bool IsLikedByMe { get; set; }
        public bool IsMyPost { get; set; }
        public List<PostCommentResponse> Comments { get; set; } = new();
    }

    // Комментарий к посту
    public class PostCommentResponse
    {
        public int Id { get; set; }
        public string AuthorUsername { get; set; } = string.Empty;
        public string? AuthorAvatarUrl { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool CanDelete { get; set; }
    }

    // Ответ на переключение лайка
    public class LikeToggleResponse
    {
        public bool IsLiked { get; set; }
        public int LikesCount { get; set; }
    }

    // Элемент результата поиска пользователей
    public class UserSearchItem
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public int CompletedTasksCount { get; set; }
    }

    // Публичный профиль другого пользователя
    public class PublicUserProfileResponse
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public int CompletedTasksCount { get; set; }
        public int DayCompletedCount { get; set; }
        public int WeekCompletedCount { get; set; }
        public int MonthCompletedCount { get; set; }
        public int TotalMinutesSpent { get; set; }
        public string? FavoriteCategory { get; set; }
        public List<PublicAchievementItem> Achievements { get; set; } = new();
    }

    // Достижение в публичном профиле
    public class PublicAchievementItem
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public bool IsUnlocked { get; set; }
    }

    // Строка в списке диалогов
    public class ChatPreviewResponse
    {
        public int OtherUserId { get; set; }
        public string OtherUsername { get; set; } = string.Empty;
        public string? OtherAvatarUrl { get; set; }
        public string LastMessageText { get; set; } = string.Empty;
        public DateTime LastMessageAt { get; set; }
        public int UnreadCount { get; set; }
    }

    // Одно сообщение в чате
    public class ChatMessageResponse
    {
        public int Id { get; set; }
        public int SenderId { get; set; }
        public int ReceiverId { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public bool IsMine { get; set; }
        public bool IsRead { get; set; }
    }
}