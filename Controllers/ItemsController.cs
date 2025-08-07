using InventoryManagement.DTOs.Items;
using InventoryManagement.Services.Items;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ItemsController : ControllerBase
    {
        private readonly IItemService _itemService;

        public ItemsController(IItemService itemService)
        {
            _itemService = itemService;
        }

        [HttpPost]
        public async Task<ActionResult<ItemDto>> CreateItem([FromForm] ItemCreateDto itemDto)
        {
            try
            {
                var item = await _itemService.CreateItem(itemDto, User);
                return Ok(item);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(StatusCodes.Status502BadGateway, ex.Message);
            }
            catch (Exception ex)
            {
                // Log the error
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while creating the item");
            }
        }
        
        [HttpPost("bulk")]
        [Consumes("multipart/form-data")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> CreateItemsInBulk([FromForm] BulkItemCreateDto bulkItemDto)
        {
            try
            {
                var items = await _itemService.CreateItemsInBulk(bulkItemDto, User);
                return Ok(items);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(StatusCodes.Status502BadGateway, ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while creating items in bulk");
            }
        }


        [HttpGet("store/{storeId}")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetItemsByStore(
            Guid storeId,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var items = await _itemService.GetItemsByStore(storeId, User, fromDate, toDate);
            return Ok(items);
        }

        [HttpGet("category/{categoryId}")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetItemsByCategory(Guid categoryId)
        {
            var items = await _itemService.GetItemsByCategory(categoryId, User);
            return Ok(items);
        }

        [HttpGet("low-stock/{storeId}")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetLowStockItems(Guid storeId)
        {
            var items = await _itemService.GetLowStockItems(storeId, User);
            return Ok(items);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ItemDto>> GetItem(Guid id)
        {
            var item = await _itemService.GetItemById(id, User);
            return Ok(item);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<ItemDto>> UpdateItem(Guid id, [FromForm] ItemUpdateDto itemDto)
        {
            var item = await _itemService.UpdateItem(id, itemDto, User);
            return Ok(item);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteItem(Guid id)
        {
            await _itemService.DeleteItem(id, User);
            return NoContent();
        }

        [HttpGet("storage-locations/{storeId}")]
        public async Task<ActionResult<IEnumerable<int>>> GetUsedStorageLocations(Guid storeId)
        {
            var locations = await _itemService.GetUsedStorageLocations(storeId, User);
            return Ok(locations);
        }

        [HttpGet("search/{storeId}")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> SearchItems(
            Guid storeId,
            [FromQuery] string searchTerm,
            [FromQuery] string productType = null,
            [FromQuery] string categoryId = null,
            [FromQuery] Dictionary<string, string> attributes = null)
        {
            var items = await _itemService.SearchItems(storeId, searchTerm, productType, categoryId, attributes, User);
            return Ok(items);
        }

        [HttpGet("filter/{storeId}")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> FilterItems(
            Guid storeId,
            [FromQuery] string productType = null,
            [FromQuery] string categoryId = null,
            [FromQuery] Dictionary<string, string> attributes = null)
        {
            var items = await _itemService.FilterItems(storeId, productType, categoryId, attributes, User);
            return Ok(items);
        }
    }
}