using InventoryManagement.Models;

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
        public string? Notes { get; set; }
        public List<SaleItemDto> Items { get; set; }
        public DiscountType DiscountType { get; set; } 
        public decimal DiscountValue { get; set; } 
        public PaymentMethod PaymentMethod { get; set; } 
        public DateTime? SaleDate { get; set; }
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
        public decimal CostPrice { get; set; } // Add this
        public decimal ProfitMarginPercentage { get; set; } // Add this
        public int StorageLocation { get; set; } // Add this
    }

    public class SaleResponseDto
    {
        public Guid Id { get; set; }
        public DateTime SaleDate { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DiscountedTotalPrice { get; set; } 
        public decimal DiscountAmount { get; set; } 
        public DiscountType DiscountType { get; set; }
        public decimal DiscountValue { get; set; } 
        public string Notes { get; set; }
        public Guid StoreId { get; set; }
        public string StoreName { get; set; }
        public string StorePAN { get; set; }
        public string StoreAddress { get; set; }
        public string StorePhone { get; set; }
        public string CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string CustomerAddress { get; set; }
        public string CustomerPhone { get; set; }
        public string SellerId { get; set; }
        public string SellerName { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public List<SaleItemResponseDto> Items { get; set; }
    }

    public class CustomerTransactionHistoryDto
    {
        public string CustomerId { get; set; }
        public string CustomerName { get; set; }
        public decimal TotalAmountSpent { get; set; }
        public List<CustomerPurchaseDto> Purchases { get; set; }
    }

    public class CustomerPurchaseDto
    {
        public Guid SaleId { get; set; }
        public DateTime SaleDate { get; set; }
        public Guid StoreId { get; set; }
        public string StoreName { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal DiscountedTotalPrice { get; set; }
        public decimal DiscountAmount { get; set; }
        public DiscountType DiscountType { get; set; }
        public decimal DiscountValue { get; set; }
        public List<SaleItemResponseDto> Items { get; set; }
    }
    
    public class SaleItemUpdateDto
    {
        public Guid ItemId { get; set; }
        public int OriginalQuantity { get; set; }
        public int NewQuantity { get; set; }
        public bool IsReturned { get; set; }
        public Guid? ExchangeItemId { get; set; }
        public int? ExchangeQuantity { get; set; }
    }

    public class SaleUpdateDto
    {
        public List<SaleItemUpdateDto> Items { get; set; }
        public string? Notes { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public DiscountType DiscountType { get; set; }  
        public decimal DiscountValue { get; set; }
    }
    
    public class SalesByStoreResponseDto
    {
        public IEnumerable<SaleResponseDto> Sales { get; set; }
        public decimal TotalSalesAmount { get; set; }
    }
}