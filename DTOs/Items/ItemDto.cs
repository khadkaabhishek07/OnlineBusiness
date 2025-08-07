using InventoryManagement.DTOs.ItemImages;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.DTOs.Items
{
    // ItemDto.cs
    public class ItemDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public decimal CostPrice { get; set; }
        public decimal ProfitMarginPercentage { get; set; }
        public int Quantity { get; set; }
        public int LowStockThreshold { get; set; }
        public int StorageLocation { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string Supplier { get; set; }
        public Gender? Gender { get; set; }
        public Guid CategoryId { get; set; }
        public Guid StoreId { get; set; }
        public string CategoryName { get; set; }
        public string ProductType { get; set; }
        public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>();
        public List<ItemImageDto> Images { get; set; } = new List<ItemImageDto>();

    }

    // ItemCreateDto.cs
    public class ItemCreateDto
    {
        [Required]
        public string Name { get; set; }

        public string? Description { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal CostPrice { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(0, int.MaxValue)]
        public int LowStockThreshold { get; set; } = 5;

        [Required]
        [Range(1, int.MaxValue)]
        public int StorageLocation { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Supplier { get; set; }
        public Gender? Gender { get; set; }

        [Required]
        public Guid CategoryId { get; set; }

        [Required]
        public Guid StoreId { get; set; }

        [Required]
        public string ProductType { get; set; }

        public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>();
        public List<IFormFile> ImageFiles { get; set; } = new List<IFormFile>();
    }

    // ItemUpdateDto.cs
    public class ItemUpdateDto
    {
        [Required]
        public string Name { get; set; }

        public string? Description { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal CostPrice { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Required]
        [Range(0, int.MaxValue)]
        public int Quantity { get; set; }

        [Range(0, int.MaxValue)]
        public int LowStockThreshold { get; set; } = 5;

        [Required]
        [Range(1, int.MaxValue)]
        public int StorageLocation { get; set; }
        public string Supplier { get; set; }
        public Gender? Gender { get; set; }

        [Required]
        public Guid CategoryId { get; set; }

        [Required]
        public string ProductType { get; set; }

        public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>();
        public List<IFormFile> ImageFiles { get; set; } = new List<IFormFile>();
        public List<Guid> ImagesToDelete { get; set; } = new List<Guid>();
    }
    
    public class BulkItemCreateDto
    {
        [Required]
        [FromForm]
        public ItemBaseInfoDto BaseInfo { get; set; }

        [Required]
        [FromForm]
        public List<ItemVariantDto> Variants { get; set; } = new List<ItemVariantDto>();
    }

    public class ItemBaseInfoDto
    {
        [Required]
        public string Name { get; set; }

        public string? Description { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal CostPrice { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        [Range(0, int.MaxValue)]
        public int LowStockThreshold { get; set; } = 5;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Supplier { get; set; }
        public Gender? Gender { get; set; }

        [Required]
        public Guid CategoryId { get; set; }

        [Required]
        public Guid StoreId { get; set; }

        [Required]
        public string ProductType { get; set; }

        public List<IFormFile> ImageFiles { get; set; } = new List<IFormFile>();
    }

    public class ItemVariantDto
    {
        [Required]
        public int Quantity { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int StorageLocation { get; set; }

        [Required]
        public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>();
    }
}