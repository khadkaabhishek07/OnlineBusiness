namespace InventoryManagement.Models
{
    public class Category
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Foreign key
        public Guid StoreId { get; set; }
        public Store Store { get; set; }

        // Navigation properties
        public ICollection<Item> Items { get; set; } = new List<Item>();
    }
}