using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BookStoreAPI.Migrations
{
    /// <inheritdoc />
    public partial class SeedBooks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Books",
                columns: new[] { "Id", "Author", "Category", "Description", "Price", "Stock", "Title" },
                values: new object[,]
                {
                    { 1, "Robert C. Martin", "Programming", "A handbook of agile software craftsmanship.", 33.99m, 25, "Clean Code" },
                    { 2, "Andrew Hunt and David Thomas", "Programming", "Your journey to mastery.", 39.50m, 18, "The Pragmatic Programmer" },
                    { 3, "Erich Gamma et al.", "Programming", "Elements of reusable object-oriented software.", 44.95m, 12, "Design Patterns" },
                    { 4, "Frank Herbert", "Science Fiction", "A science fiction epic set on the desert planet Arrakis.", 14.99m, 40, "Dune" },
                    { 5, "Douglas Adams", "Science Fiction", "A comedic science fiction journey through space.", 11.25m, 30, "The Hitchhiker's Guide to the Galaxy" },
                    { 6, "Yuval Noah Harari", "History", "A brief history of humankind.", 18.00m, 22, "Sapiens" },
                    { 7, "J.R.R. Tolkien", "Fantasy", "Bilbo Baggins' unexpected adventure.", 12.99m, 35, "The Hobbit" },
                    { 8, "George R.R. Martin", "Fantasy", "The first book of A Song of Ice and Fire.", 16.50m, 0, "A Game of Thrones" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Books",
                keyColumn: "Id",
                keyValue: 8);
        }
    }
}
