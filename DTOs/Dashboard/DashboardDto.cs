namespace InventoryManagement.DTOs.Dashboard
{
    public class CategoryItemCountDto
    {
        public string CategoryName { get; set; }
        public int ItemCount { get; set; }
    }

    public class InventoryStatsDto
    {
        public int TotalItems { get; set; }
        public int TotalCategories { get; set; }
        public int LowStockItems { get; set; }
        public int OutOfStockItems { get; set; }
        public List<CategoryItemCountDto> ItemsByCategory { get; set; }
    }

    public class TopSellingItemDto
    {
        public Guid ItemId { get; set; }
        public string ItemName { get; set; }
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class SalesStatsDto
    {
        public int TotalSales { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageSaleAmount { get; set; }
        public decimal TotalCostPrice { get; set; } 
        public decimal TotalProfit { get; set; } 
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public List<TopSellingItemDto> TopSellingItems { get; set; }
        public List<TopSellingItemDto> LeastSellingItems { get; set; }
    }
}