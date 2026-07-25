using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Roadmap.Application;

namespace Roadmap.Api.Controllers;

[ApiController]
[Route("products")]
public class ProductsController(ProductService products, IProductReadQueries queries, IMemoryCache cache) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await products.ListAsync(ct));

    // Cached read (part 5): first hit queries, next hits are served from memory for 30s.
    [HttpGet("low-stock")]
    public async Task<IActionResult> LowStock(CancellationToken ct)
    {
        var result = await cache.GetOrCreateAsync("low-stock", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
            return await queries.GetLowStockAsync(threshold: 5, ct);
        });
        return Ok(new { cachedUntil = DateTime.UtcNow, items = result });
    }

    [HttpPost]
    [Authorize(Roles = "manager")]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken ct) =>
        Ok(await products.CreateAsync(request.Name, request.Price, request.Stock, ct));

    [HttpPost("{id:int}/reserve")]
    [Authorize]
    public async Task<IActionResult> Reserve(int id, [FromQuery] int quantity, CancellationToken ct)
    {
        try { return Ok(await products.ReserveAsync(id, quantity, ct)); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (InvalidOperationException ex) { return Conflict(new { error = ex.Message }); }
    }
}

public record CreateProductRequest(string Name, decimal Price, int Stock);
