using Microsoft.EntityFrameworkCore;
using RandomTaskManager.Models.Entities;
using RandomTaskManager.Models.Enums;
using Task = RandomTaskManager.Models.Entities.Task;

namespace RandomTaskManager.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Task> Tasks => Set<Task>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Achievement> Achievements => Set<Achievement>();
        public DbSet<UserLimit> UserLimits => Set<UserLimit>();
        public DbSet<Post> Posts => Set<Post>();
        public DbSet<PostComment> PostComments => Set<PostComment>();
        public DbSet<PostLike> PostLikes => Set<PostLike>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Task>()
                .HasMany(t => t.Tags)
                .WithMany(t => t.Tasks); // Настройка связи многие-ко-многим между задачами и тегами

            modelBuilder.Entity<User>()
                .HasMany(u => u.Achievements)
                .WithMany(a => a.Users); // Настройка связи многие-ко-многим между пользователями и достижениями

            // Один пользователь может поставить только один лайк на конкретный пост
            modelBuilder.Entity<PostLike>()
                .HasIndex(l => new { l.PostId, l.UserId })
                .IsUnique();

            // При удалении поста автоматически удаляются его комментарии и лайки
            modelBuilder.Entity<PostComment>()
                .HasOne(c => c.Post)
                .WithMany(p => p.Comments)
                .HasForeignKey(c => c.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<PostLike>()
                .HasOne(l => l.Post)
                .WithMany(p => p.Likes)
                .HasForeignKey(l => l.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            // Тестовый пользователь
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    Username = "TestUser",
                    Email = "student@nsu.ru",
                    PasswordHash = "test_hash_123",
                    Role = Role.User,
                    CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                }
            );
        }
    }
}