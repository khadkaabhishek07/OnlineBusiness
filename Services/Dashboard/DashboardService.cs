using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Dashboard;
using InventoryManagement.Models;
using InventoryManagement.Services.Stores;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryManagement.Services.Dashboard
{
    public class DashboardService : IDashboardService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IStoreService _storeService;

        public DashboardService(
            ApplicationDbContext context,
            UserManager<User> userManager,
            IStoreService storeService)
        {
            _context = context;
            _userManager = userManager;
            _storeService = storeService;
        }

        public async Task<InventoryStatsDto> GetInventoryStats(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var stats = new InventoryStatsDto
            {
                TotalItems = await _context.Items.CountAsync(i => i.StoreId == storeId && !i.IsDeleted),
                TotalCategories = await _context.Categories.CountAsync(c => c.StoreId == storeId && !c.IsDeleted),
                LowStockItems = await _context.Items
                    .Where(i => i.StoreId == storeId && i.Quantity <= i.LowStockThreshold && !i.IsDeleted)
                    .CountAsync(),
                OutOfStockItems = await _context.Items
                    .Where(i => i.StoreId == storeId && i.Quantity == 0 && !i.IsDeleted)
                    .CountAsync(),
                ItemsByCategory = await _context.Categories
                    .Where(c => c.StoreId == storeId && !c.IsDeleted)
                    .Select(c => new CategoryItemCountDto
                    {
                        CategoryName = c.Name,
                        ItemCount = c.Items.Count
                    })
                    .ToListAsync()
            };

            return stats;
        }

        public async Task<SalesStatsDto> GetSalesStats(Guid storeId, DateTime startDate, DateTime endDate, ClaimsPrincipal userPrincipal)
        {
            startDate = startDate.AddHours(-5).AddMinutes(-45);
            endDate = endDate.AddHours(-5).AddMinutes(-45);
            
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            // Validate date range
            if (startDate > endDate)
            {
                throw new ArgumentException("Start date must be before end date");
            }

            // Get sales in the date range
            var sales = await _context.Sales
                .Where(s => s.StoreId == storeId && s.SaleDate >= startDate && s.SaleDate <= endDate)
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Item)
                .ToListAsync();

            // Get items created in the date range and their total cost price
            var itemsCreatedInPeriod = await _context.Items
                .Where(i => i.StoreId == storeId && 
                            !i.IsDeleted &&
                           i.CreatedAt >= startDate && 
                           i.CreatedAt <= endDate)
                .ToListAsync();

            var totalCostPrice = itemsCreatedInPeriod.Sum(i => i.CostPrice * i.Quantity);

            // Calculate stats
            var stats = new SalesStatsDto
            {
                TotalSales = sales.Count,
                TotalRevenue = sales.Sum(s => s.DiscountedTotalPrice),
                AverageSaleAmount = sales.Any() ? sales.Average(s => s.TotalAmount) : 0,
                TotalCostPrice = totalCostPrice,
                TotalProfit = sales.Sum(s => s.TotalAmount) - totalCostPrice, // Calculate profit
                StartDate = startDate,
                EndDate = endDate
            };

            // Get top selling items
            var itemSales = sales
                .SelectMany(s => s.SaleItems)
                .GroupBy(si => si.ItemId)
                .Select(g => new
                {
                    ItemId = g.Key,
                    ItemName = g.First().Item.Name,
                    TotalQuantity = g.Sum(si => si.Quantity),
                    TotalRevenue = g.Sum(si => si.TotalPrice)
                })
                .OrderByDescending(x => x.TotalQuantity)
                .ToList();

            stats.TopSellingItems = itemSales
                .Take(5)
                .Select(x => new TopSellingItemDto
                {
                    ItemId = x.ItemId,
                    ItemName = x.ItemName,
                    QuantitySold = x.TotalQuantity,
                    Revenue = x.TotalRevenue
                })
                .ToList();

            stats.LeastSellingItems = itemSales
                .TakeLast(5)
                .OrderBy(x => x.TotalQuantity)
                .Select(x => new TopSellingItemDto
                {
                    ItemId = x.ItemId,
                    ItemName = x.ItemName,
                    QuantitySold = x.TotalQuantity,
                    Revenue = x.TotalRevenue
                })
                .ToList();

            return stats;
        }
    }
}