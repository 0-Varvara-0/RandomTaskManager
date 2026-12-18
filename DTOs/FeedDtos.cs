namespace RandomTaskManager.DTOs
{
    // DTO для ответа на запрос поста с комментариями и лайками
    public class PostResponseDto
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

        public List<PostCommentDto> Comments { get; set; } = new();
    }

    // DTO для комментария к посту
    public class PostCommentDto
    {
        public int Id { get; set; }
        public string AuthorUsername { get; set; } = string.Empty;
        public string? AuthorAvatarUrl { get; set; }
        public string Text { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool CanDelete { get; set; } // Можно удалить свой комментарий или любой комментарий под своим постом
    }

    // DTO для создания комментария к посту
    public class CreateCommentRequestDto
    {
        public string Text { get; set; } = string.Empty;
    }
}