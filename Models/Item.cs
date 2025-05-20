using InventoryManagement.Models;
using Microsoft.EntityFrameworkCore;

public class Item
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string Description { get; set; }
    public decimal Price { get; set; }
    public decimal CostPrice { get; set; }
    public decimal ProfitMarginPercentage { get; set; }
    public int Quantity { get; set; }
    public int LowStockThreshold { get; set; } = 5;
    public int StorageLocation { get; set; } // Add this (shelf number)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Foreign keys
    public Guid CategoryId { get; set; }
    public Category Category { get; set; }

    public Guid StoreId { get; set; }
    public Store Store { get; set; }

    // Navigation properties
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
}