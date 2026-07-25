using Dapper;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Roadmap.Application;
using Roadmap.Domain;

namespace Roadmap.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(b =>
        {
            b.Property(p => p.Name).IsRequired().HasMaxLength(120);
            b.Property(p => p.Price).HasPrecision(10, 2);
            b.HasIndex(p => p.Name).IsUnique();
        });
    }
}

// Adapter: EF Core implements the application's repository port.
public class EfProductRepository(AppDbContext db) : IProductRepository
{
    public Task<Product?> GetAsync(int id, CancellationToken ct = default) =>
        db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct = default) =>
        await db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync(ct);

    public async Task AddAsync(Product product, CancellationToken ct = default) =>
        await db.Products.AddAsync(product, ct);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

// Read-side adapter: Dapper for hand-tuned SQL on the same database.
public class DapperProductReadQueries(string connectionString) : IProductReadQueries
{
    public async Task<IReadOnlyList<ProductSummary>> GetLowStockAsync(int threshold, CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection(connectionString);
        var rows = await connection.QueryAsync<ProductSummary>(
            "select Id, Name, Stock from Products where Stock < @threshold order by Stock asc",
            new { threshold });
        return rows.ToList();
    }
}
