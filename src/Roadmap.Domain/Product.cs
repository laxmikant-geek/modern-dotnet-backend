namespace Roadmap.Domain;

public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }

    public void Reserve(int quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        if (quantity > Stock) throw new InvalidOperationException($"Only {Stock} left in stock.");
        Stock -= quantity;
    }
}
