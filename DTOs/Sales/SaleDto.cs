namespace InventoryManagement.DTOs.Sales
{
    public class SaleItemDto
    {
        public Guid ItemId { get; set; }
        public int Quantity { get; set; }
    }

    public class SaleCreateDto
    {
        public Guid StoreId { get; set; }
        public string CustomerId { get; set; }
        public string Notes { get; set; }
        public List<SaleItemDto> Items { get; set; }
    }

    public class SaleItemResponseDto
    {
        public Guid ItemId { get; set; }
        public string ItemName { get; set; }
        public string ItemDescription { get; set; }
        public string CategoryName { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
    }

    public class SaleResponseDto
    {
        public Guid Id { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Notes { get; set; }
        public Guid StoreId { get; set; }
        public string StoreName { get; set; }
        public string CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string SellerId { get; set; }
        public string SellerName { get; set; }
        public List<SaleItemResponseDto> Items { get; set; }
    }
}