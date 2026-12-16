using Microsoft.EntityFrameworkCore;
using RandomTaskManager.Models.Entities;
using RandomTaskManager.Models.Enums;
using Task = RandomTaskManager.Models.Entities.Task; // чтобы не было конфликта с System.Threading.Tasks.Task
using TaskStatus = RandomTaskManager.Models.Enums.TaskStatus;

namespace RandomTaskManager.Data
{
    public class AppDbContext : DbContext
    {
        // Конструктор: получает настройки (строку подключения к Postgres) и передает их базовому классу DbContext
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

        // Таблицы базы данных
        public DbSet<Task> Tasks => Set<Task>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Tag> Tags => Set<Tag>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Achievement> Achievements => Set<Achievement>();
        public DbSet<UserLimit> UserLimits => Set<UserLimit>();

        // Создание структуры БД
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // Вызов стандартных настроек

            // Настройка связи "многие-ко-многим" между Task и Tag
            modelBuilder.Entity<Task>()
                .HasMany(t => t.Tags)
                .WithMany(t => t.Tasks);

            // Настройка связи "многие-ко-многим" между User и Achievement
            modelBuilder.Entity<User>()
                .HasMany(u => u.Achievements)
                .WithMany(a => a.Users);

            // Создаем тестового пользователя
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

            // Добавляем базовые категории задач
            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Спорт и Здоровье", Description = "Физические упражнения и активность" },
                new Category { Id = 2, Name = "Обучение и Развитие", Description = "Чтение, языки, программирование" },
                new Category { Id = 3, Name = "Быт и Органайзер", Description = "Уборка, планирование, порядок" }
            );

            // Сидинг каталога задач для разных периодов
            modelBuilder.Entity<Task>().HasData(
                // Дневные задачи
                new Task { Id = 1, Title = "Сделать 20 отжиманий", Description = "Быстрый разгон крови", Difficulty = Difficulty.Easy, Status = TaskStatus.Available, Period = Period.Day, CategoryId = 1, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },
                new Task { Id = 2, Title = "Выпить 2 литра воды", Description = "Поддержание водного баланса", Difficulty = Difficulty.Easy, Status = TaskStatus.Available, Period = Period.Day, CategoryId = 1, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },

                // Недельные задачи
                new Task { Id = 3, Title = "Прочитать 100 страниц книги", Description = "Любая художественная или учебная литература", Difficulty = Difficulty.Medium, Status = TaskStatus.Available, Period = Period.Week, CategoryId = 2, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) },

                // Месячные задачи
                new Task { Id = 4, Title = "Пройти модуль онлайн-курса", Description = "Завершить все лекции и практические задания", Difficulty = Difficulty.Hard, Status = TaskStatus.Available, Period = Period.Month, CategoryId = 2, CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) }
            );

            // Сидинг достижений
            modelBuilder.Entity<Achievement>().HasData(
                new Achievement
                {
                    Id = 1,
                    Title = "Первый шаг",
                    Description = "Выполнить свою самую первую задачу",
                    Icon = "🏆",
                    Conditions = "Complete_1",
                    Type = AchievementType.Permanent
                },
                new Achievement
                {
                    Id = 2,
                    Title = "Продуктивный старт",
                    Description = "Выполнить 3 задачи",
                    Icon = "🔥",
                    Conditions = "Complete_3",
                    Type = AchievementType.Permanent
                },
                new Achievement
                {
                    Id = 3,
                    Title = "Спортсмен",
                    Description = "Выполнить задачу из категории «Спорт и Здоровье»",
                    Icon = "💪",
                    Conditions = "Category_1",
                    Type = AchievementType.Personal
                },
                new Achievement
                {
                    Id = 4,
                    Title = "Покоритель недели",
                    Description = "Выполнить недельную задачу",
                    Icon = "📅",
                    Conditions = "Period_Week",
                    Type = AchievementType.Seasonal
                }
            );

            // Сидинг базовых тегов
            modelBuilder.Entity<Tag>().HasData(
                new Tag { Id = 1, Name = "#быстро" },
                new Tag { Id = 2, Name = "#здоровье" },
                new Tag { Id = 3, Name = "#саморазвитие" },
                new Tag { Id = 4, Name = "#челлендж" }
            );
        }
    }
}