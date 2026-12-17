using Microsoft.EntityFrameworkCore;
using RandomTaskManager.Models.Entities;
using RandomTaskManager.Models.Enums;
using Task = System.Threading.Tasks.Task;

namespace RandomTaskManager.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext db)
    {
        await SeedCategoriesAsync(db);
        await SeedTagsAsync(db);
        await SeedAchievementsAsync(db);
    }

    // Метод для заполнения базы данных категориями
    private static async Task SeedCategoriesAsync(AppDbContext db)
    {
        var categories = new[]
        {
            "Спорт и здоровье",
            "Учёба и навыки",
            "Дом и порядок",
            "Творчество",
            "Продуктивность и работа",
            "Финансы",
            "Социализация и общение",
            "Отдых и ментальное здоровье"
        };

        // Проверяем, существуют ли категории в базе данных, и добавляем их при необходимости
        bool changed = false;
        foreach (var name in categories)
        {
            bool exists = await db.Categories.AnyAsync(c => c.Name == name);
            if (!exists)
            {
                db.Categories.Add(new Category { Name = name });
                changed = true;
            }
        }

        if (changed)
            await db.SaveChangesAsync();
    }

    // Метод для заполнения базы данных тегами
    private static async Task SeedTagsAsync(AppDbContext db)
    {
        var tags = new[]
        {
            "#быстро",
            "#здоровье",
            "#саморазвитие",
            "#челлендж",
            "#фокус",
            "#отдых"
        };

        bool changed = false;
        foreach (var name in tags)
        {
            bool exists = await db.Tags.AnyAsync(t => t.Name == name);
            if (!exists)
            {
                db.Tags.Add(new Tag { Name = name });
                changed = true;
            }
        }

        if (changed)
            await db.SaveChangesAsync();
    }

    // Метод для заполнения базы данных достижениями
    private static async Task SeedAchievementsAsync(AppDbContext db)
    {
        var achievements = new[]
        {
            // За количество выполненных задач
            new Achievement { Title = "Первый шаг", Description = "Выполните свою самую первую задачу", Icon = "🏆", Conditions = "Complete_1", Type = AchievementType.Permanent },
            new Achievement { Title = "Продуктивный старт", Description = "Выполните 3 задачи", Icon = "🔥", Conditions = "Complete_3", Type = AchievementType.Permanent },
            new Achievement { Title = "Уверенный старт", Description = "Выполните 10 задач", Icon = "🚀", Conditions = "Complete_10", Type = AchievementType.Permanent },
            new Achievement { Title = "Мастер дел", Description = "Выполните 25 задач", Icon = "⭐", Conditions = "Complete_25", Type = AchievementType.Permanent },
            new Achievement { Title = "Легенда продуктивности", Description = "Выполните 50 задач", Icon = "👑", Conditions = "Complete_50", Type = AchievementType.Permanent },

            // За периоды
            new Achievement { Title = "Властелин дня", Description = "Выполните 5 дневных задач", Icon = "☀️", Conditions = "Period_Day_5", Type = AchievementType.Seasonal },
            new Achievement { Title = "Покоритель недели", Description = "Выполните недельную задачу", Icon = "📅", Conditions = "Period_Week", Type = AchievementType.Seasonal },
            new Achievement { Title = "Стратег", Description = "Выполните месячную задачу", Icon = "🗓️", Conditions = "Period_Month_1", Type = AchievementType.Seasonal },

            // За категории и разнообразие
            new Achievement { Title = "Спортсмен", Description = "Выполните задачу из категории «Спорт и здоровье»", Icon = "💪", Conditions = "Category_1", Type = AchievementType.Personal },
            new Achievement { Title = "Разносторонний", Description = "Выполните задачи в 3 разных категориях", Icon = "🎯", Conditions = "Categories_3", Type = AchievementType.Personal },
            new Achievement { Title = "Универсал", Description = "Выполните задачи в 5 разных категориях", Icon = "🌈", Conditions = "Categories_5", Type = AchievementType.Personal }
        };

        // Проверяем, существуют ли достижения в базе данных, и обновляем их при необходимости
        bool changed = false;
        foreach (var item in achievements)
        {
            var existing = await db.Achievements.FirstOrDefaultAsync(a => a.Conditions == item.Conditions);
            if (existing == null)
            {
                db.Achievements.Add(item);
                changed = true;
            }
            else if (existing.Title != item.Title || existing.Description != item.Description || existing.Icon != item.Icon || existing.Type != item.Type)
            {
                existing.Title = item.Title;
                existing.Description = item.Description;
                existing.Icon = item.Icon;
                existing.Type = item.Type;
                changed = true;
            }
        }

        if (changed)
            await db.SaveChangesAsync();
    }
}