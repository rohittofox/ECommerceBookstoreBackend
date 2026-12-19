using BookStoreAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace BookStoreAPI.Data;

/// <summary>
/// The bridge between the C# entities and the SQL Server database.
/// Each DbSet below becomes a table.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Book> Books => Set<Book>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    // Rules that data annotations can't express (precision, relationships, delete behaviour).
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>(entity =>
        {
            entity.Property(b => b.Price).HasPrecision(10, 2);
            entity.HasIndex(b => b.Category); // speeds up filtering by category

            // Sample data, inserted by a migration. Ids must be fixed so EF Core can track the rows.
            entity.HasData(
                new Book { Id = 1, Title = "Clean Code", Author = "Robert C. Martin", Description = "A handbook of agile software craftsmanship.", Price = 33.99m, Stock = 25, Category = "Programming" },
                new Book { Id = 2, Title = "The Pragmatic Programmer", Author = "Andrew Hunt and David Thomas", Description = "Your journey to mastery.", Price = 39.50m, Stock = 18, Category = "Programming" },
                new Book { Id = 3, Title = "Design Patterns", Author = "Erich Gamma et al.", Description = "Elements of reusable object-oriented software.", Price = 44.95m, Stock = 12, Category = "Programming" },
                new Book { Id = 4, Title = "Dune", Author = "Frank Herbert", Description = "A science fiction epic set on the desert planet Arrakis.", Price = 14.99m, Stock = 40, Category = "Science Fiction" },
                new Book { Id = 5, Title = "The Hitchhiker's Guide to the Galaxy", Author = "Douglas Adams", Description = "A comedic science fiction journey through space.", Price = 11.25m, Stock = 30, Category = "Science Fiction" },
                new Book { Id = 6, Title = "Sapiens", Author = "Yuval Noah Harari", Description = "A brief history of humankind.", Price = 18.00m, Stock = 22, Category = "History" },
                new Book { Id = 7, Title = "The Hobbit", Author = "J.R.R. Tolkien", Description = "Bilbo Baggins' unexpected adventure.", Price = 12.99m, Stock = 35, Category = "Fantasy" },
                new Book { Id = 8, Title = "A Game of Thrones", Author = "George R.R. Martin", Description = "The first book of A Song of Ice and Fire.", Price = 16.50m, Stock = 0, Category = "Fantasy" });
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(o => o.TotalAmount).HasPrecision(12, 2);

            // Store the enum as text ("Pending") instead of a number (0).
            entity.Property(o => o.Status)
                  .HasConversion<string>()
                  .HasMaxLength(20);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.Property(i => i.UnitPrice).HasPrecision(10, 2);

            // Order 1 --- * OrderItems. Deleting an order also deletes its items.
            entity.HasOne(i => i.Order)
                  .WithMany(o => o.OrderItems)
                  .HasForeignKey(i => i.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Book 1 --- * OrderItems. A book that appears in an order can't be deleted.
            entity.HasOne(i => i.Book)
                  .WithMany(b => b.OrderItems)
                  .HasForeignKey(i => i.BookId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
