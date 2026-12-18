namespace RandomTaskManager.DTOs
{
    // DTO для отображения информации о пользователе в списке поиска
    public class UserSearchItemDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public int CompletedTasksCount { get; set; }
    }

    // DTO для отображения информации о чате
    public class ChatPreviewDto
    {
        public int OtherUserId { get; set; }
        public string OtherUsername { get; set; } = string.Empty;
        public string? OtherAvatarUrl { get; set; }
        public string LastMessageText { get; set; } = string.Empty;
        public DateTime LastMessageAt { get; set; }
        public int UnreadCount { get; set; }
    }

    // DTO для отображения информации о сообщении в чате
    public class ChatMessageDto
    {
        public int Id { get; set; }
        public int SenderId { get; set; }
        public int ReceiverId { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public bool IsMine { get; set; }
        public bool IsRead { get; set; }
    }

    // DTO для отправки сообщения
    public class SendMessageRequestDto
    {
        public string Text { get; set; } = string.Empty;
    }
}