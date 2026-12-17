namespace RandomTaskManager.DTOs
{
    public class AchievementDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsUnlocked { get; set; } // Получена ли ачивка текущим пользователем
    }

    // DTO для передачи информации о профиле пользователя
    public class UserProfileDto
    {
        public int UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public int CompletedTasksCount { get; set; }
        public int DayCompletedCount { get; set; }
        public int WeekCompletedCount { get; set; }
        public int MonthCompletedCount { get; set; }
        public int TotalMinutesSpent { get; set; }
        public string? FavoriteCategory { get; set; }
        public List<AchievementDto> Achievements { get; set; } = new();
    }
}