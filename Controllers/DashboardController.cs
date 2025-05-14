using InventoryManagement.DTOs.Dashboard;
using InventoryManagement.Services.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("inventory/{storeId}")]
        public async Task<ActionResult<InventoryStatsDto>> GetInventoryStats(Guid storeId)
        {
            var stats = await _dashboardService.GetInventoryStats(storeId, User);
            return Ok(stats);
        }

        [HttpGet("sales/{storeId}")]
        public async Task<ActionResult<SalesStatsDto>> GetSalesStats(
            Guid storeId,
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate)
        {
            var stats = await _dashboardService.GetSalesStats(storeId, startDate, endDate, User);
            return Ok(stats);
        }
    }
}