namespace InventoryManagement.Models
{
    public class SaleItem
    {
        public Guid Id { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }

        // Foreign keys
        public Guid SaleId { get; set; }
        public Sale Sale { get; set; }

        public Guid ItemId { get; set; }
        public Item Item { get; set; }
    }
}