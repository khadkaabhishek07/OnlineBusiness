using InventoryManagement.DTOs.Dashboard;
using System.Security.Claims;

namespace InventoryManagement.Services.Dashboard
{
    public interface IDashboardService
    {
        Task<InventoryStatsDto> GetInventoryStats(Guid storeId, ClaimsPrincipal user);
        Task<SalesStatsDto> GetSalesStats(Guid storeId, DateTime startDate, DateTime endDate, ClaimsPrincipal user);
    }
}