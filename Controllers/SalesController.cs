using InventoryManagement.DTOs.Sales;
using InventoryManagement.Services.Sales;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SalesController : ControllerBase
    {
        private readonly ISaleService _saleService;

        public SalesController(ISaleService saleService)
        {
            _saleService = saleService;
        }

        [HttpPost]
        public async Task<ActionResult<SaleResponseDto>> CreateSale(SaleCreateDto saleDto)
        {
            try
            {
                var sale = await _saleService.CreateSale(saleDto, User);
                return Ok(sale);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("store/{storeId}")]
        public async Task<ActionResult<IEnumerable<SaleResponseDto>>> GetSalesByStore(Guid storeId)
        {
            try
            {
                var sales = await _saleService.GetSalesByStore(storeId, User);
                return Ok(sales);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<SaleResponseDto>> GetSale(Guid id)
        {
            try
            {
                var sale = await _saleService.GetSaleById(id, User);
                return Ok(sale);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSale(Guid id)
        {
            try
            {
                await _saleService.DeleteSale(id, User);
                return NoContent();
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        // In SalesController.cs
        [HttpGet("customer/{customerId}/{storeId}")]
        public async Task<ActionResult<CustomerTransactionHistoryDto>> GetCustomerTransactionHistory(
    string customerId,
    Guid storeId)
        {
            try
            {
                var history = await _saleService.GetCustomerTransactionHistory(customerId, storeId, User);
                return Ok(history);
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}