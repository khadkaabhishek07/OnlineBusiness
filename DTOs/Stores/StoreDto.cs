namespace InventoryManagement.DTOs.Stores
{
    public class StoreDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Address { get; set; }
        public DateTime CreatedAt { get; set; }
        public string OwnerId { get; set; }
    }

    public class StoreCreateDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Address { get; set; }
    }
}