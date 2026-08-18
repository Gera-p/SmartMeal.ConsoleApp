using Microsoft.EntityFrameworkCore;

namespace SmartMeal.ConsoleApp;

public class SmartMealContext : DbContext
{
    // Обязательный конструктор для DI
    public SmartMealContext(DbContextOptions<SmartMealContext> options)
        : base(options) { }

    public DbSet<DishEntity> Dishes { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DishEntity>(e =>
        {
            e.HasKey(x => x.Article); // PK по артикулу
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Price).HasColumnType("decimal(18,2)");
            e.Property(x => x.FullPath).HasMaxLength(500);
        });
    }
}