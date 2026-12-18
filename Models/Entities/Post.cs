namespace RandomTaskManager.Models.Entities
{
    public class Post
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;

        public string Description { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Связанные комментарии и лайки
        public List<PostComment> Comments { get; set; } = new();
        public List<PostLike> Likes { get; set; } = new();
    }
}