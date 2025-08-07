using InventoryManagement.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

public class Item
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public decimal CostPrice { get; set; }
    public decimal ProfitMarginPercentage { get; set; }
    public int Quantity { get; set; }
    public int LowStockThreshold { get; set; } = 5;
    public int StorageLocation { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; } = false; 
    public string Supplier { get; set; }
    public Gender? Gender { get; set; }


    // Foreign keys
    public Guid CategoryId { get; set; }
    public Category Category { get; set; }

    public Guid StoreId { get; set; }
    public Store Store { get; set; }

    // Product type (clothing, toy, etc.)
    public string ProductType { get; set; }

    // Navigation properties
    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    public ICollection<ItemAttribute> Attributes { get; set; } = new List<ItemAttribute>();
    public ICollection<ItemImage> Images { get; set; } = new List<ItemImage>();

}

// ItemAttribute.cs
public class ItemAttribute
{
    public Guid Id { get; set; }
    public Guid ItemId { get; set; }
    public Item Item { get; set; }

    public string AttributeName { get; set; } // "Size", "Color", "AgeGroup", etc.
    public string AttributeValue { get; set; } // "XL", "Red", "5-7 years", etc.
}

// AttributeDefinition.cs (for predefined attributes)
public class AttributeDefinition
{
    public Guid Id { get; set; }
    public Guid StoreId { get; set; }
    public Store Store { get; set; }

    public string Name { get; set; } // "Size", "Color", etc.
    public string DisplayName { get; set; }
    public bool IsRequired { get; set; }
    public string DataType { get; set; } // "text", "number", "select", etc.
    public string PossibleValues { get; set; } // JSON array for select options
}

public class ItemImage
{
    public Guid Id { get; set; }
    public Guid ItemId { get; set; }
    public Item Item { get; set; }

    public string ImageUrl { get; set; }
    public string ThumbnailUrl { get; set; }
    public string DisplayUrl { get; set; }
    public string DeleteUrl { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Gender
{
    Unisex = 0,
    Boys = 1,
    Girls = 2
}