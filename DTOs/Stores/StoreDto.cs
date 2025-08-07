using InventoryManagement.DTOs.AttributeDefinitions;

namespace InventoryManagement.DTOs.Stores
{
    public class StoreDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string? PAN { get; set; }
        public string? Phone { get; set; }
        public string Address { get; set; }
        public DateTime CreatedAt { get; set; }
        public string OwnerId { get; set; }

    }

    public class StoreCreateDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string? PAN { get; set; }
        public string? Phone { get; set; }
        public string Address { get; set; }
    }

    public class StoreDetailsDto : StoreDto
    {
        public IEnumerable<AttributeDefinitionDto> AttributeDefinitions { get; set; } = new List<AttributeDefinitionDto>();
    }
}