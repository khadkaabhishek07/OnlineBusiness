namespace InventoryManagement.Models
{
    public class Sale
    {
        public Guid Id { get; set; }
        public DateTime SaleDate { get; set; } = DateTime.UtcNow;
        public decimal TotalAmount { get; set; }
        public string Notes { get; set; }

        // Foreign keys
        public Guid StoreId { get; set; }
        public Store Store { get; set; }

        public string CustomerId { get; set; }
        public User Customer { get; set; }

        public string SellerId { get; set; }
        public User Seller { get; set; }

        // Navigation properties
        public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
    }
}