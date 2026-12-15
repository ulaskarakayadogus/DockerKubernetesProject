using Microsoft.EntityFrameworkCore;

namespace DockerKubernetesProject;

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
}

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(200);
            e.Property(p => p.Price).HasPrecision(18, 2);
            e.HasData(
                new Product { Id = 1, Name = "Klavye", Price = 750m },
                new Product { Id = 2, Name = "Mouse", Price = 350m },
                new Product { Id = 3, Name = "Monitor", Price = 5200m });
        });
    }
}
