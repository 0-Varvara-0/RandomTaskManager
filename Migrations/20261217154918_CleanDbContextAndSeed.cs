using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RandomTaskManager.Migrations
{
    /// <inheritdoc />
    public partial class CleanDbContextAndSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Achievements",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Tasks",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Tasks",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Tasks",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Tasks",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Categories",
                keyColumn: "Id",
                keyValue: 2);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Achievements",
                columns: new[] { "Id", "Conditions", "Description", "Icon", "Title", "Type" },
                values: new object[,]
                {
                    { 1, "Complete_1", "Выполнить свою самую первую задачу", "🏆", "Первый шаг", 0 },
                    { 2, "Complete_3", "Выполнить 3 задачи", "🔥", "Продуктивный старт", 0 },
                    { 3, "Category_1", "Выполнить задачу из категории «Спорт и Здоровье»", "💪", "Спортсмен", 2 },
                    { 4, "Period_Week", "Выполнить недельную задачу", "📅", "Покоритель недели", 1 }
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Description", "Icon", "Name" },
                values: new object[,]
                {
                    { 1, "Физические упражнения и активность", "", "Спорт и Здоровье" },
                    { 2, "Чтение, языки, программирование", "", "Обучение и Развитие" },
                    { 3, "Уборка, планирование, порядок", "", "Быт и Органайзер" }
                });

            migrationBuilder.InsertData(
                table: "Tags",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "#быстро" },
                    { 2, "#здоровье" },
                    { 3, "#саморазвитие" },
                    { 4, "#челлендж" }
                });

            migrationBuilder.InsertData(
                table: "Tasks",
                columns: new[] { "Id", "CategoryId", "CreatedAt", "Description", "Difficulty", "DurationMinutes", "Period", "Status", "Title", "UserId" },
                values: new object[,]
                {
                    { 1, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Быстрый разгон крови", 1, 0, 0, 0, "Сделать 20 отжиманий", null },
                    { 2, 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Поддержание водного баланса", 1, 0, 0, 0, "Выпить 2 литра воды", null },
                    { 3, 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Любая художественная или учебная литература", 2, 0, 1, 0, "Прочитать 100 страниц книги", null },
                    { 4, 2, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Завершить все лекции и практические задания", 3, 0, 2, 0, "Пройти модуль онлайн-курса", null }
                });
        }
    }
}
