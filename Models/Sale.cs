namespace InventoryManagement.Models
{
    public class Sale
    {
        public Guid Id { get; set; }
        public DateTime SaleDate { get; set; } = DateTime.UtcNow;

        public decimal TotalAmount { get; set; }
        public decimal DiscountedTotalPrice { get; set; } 
        public decimal DiscountAmount { get; set; } 
        public DiscountType DiscountType { get; set; }
        public decimal DiscountValue { get; set; } 
        public string? Notes { get; set; }
        public PaymentMethod PaymentMethod { get; set; } 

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

    public enum DiscountType
    {
        None = 0,
        Percentage = 1,
        FixedAmount = 2
    }
    
    public enum PaymentMethod 
    {
        Cash = 0,
        OnlineWallet = 1,
        MobileBanking = 2,
        Credit = 3,
        PartialPayment = 4,
        Fonepay = 5
    }
}