using Roadmap.Domain;

namespace Roadmap.Application;

// Ports — the application defines what it needs; infrastructure supplies how.
public interface IProductRepository
{
    Task<Product?> GetAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct = default);
    Task AddAsync(Product product, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IProductReadQueries
{
    Task<IReadOnlyList<ProductSummary>> GetLowStockAsync(int threshold, CancellationToken ct = default);
}

// long: SQLite reports integers as Int64, and Dapper matches constructor types exactly.
public record ProductSummary(long Id, string Name, long Stock);

public class ProductService(IProductRepository repository)
{
    public Task<IReadOnlyList<Product>> ListAsync(CancellationToken ct) => repository.ListAsync(ct);

    public async Task<Product> CreateAsync(string name, decimal price, int stock, CancellationToken ct)
    {
        var product = new Product { Name = name, Price = price, Stock = stock };
        await repository.AddAsync(product, ct);
        await repository.SaveChangesAsync(ct);
        return product;
    }

    public async Task<Product> ReserveAsync(int id, int quantity, CancellationToken ct)
    {
        var product = await repository.GetAsync(id, ct)
            ?? throw new KeyNotFoundException($"Product {id} not found.");
        product.Reserve(quantity);
        await repository.SaveChangesAsync(ct);
        return product;
    }
}
