using InventoryManagement.DTOs.Stores;
using InventoryManagement.Services.Stores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class StoresController : ControllerBase
    {
        private readonly IStoreService _storeService;

        public StoresController(IStoreService storeService)
        {
            _storeService = storeService;
        }

        [HttpPost]
        public async Task<ActionResult<StoreDto>> CreateStore(StoreCreateDto storeDto)
        {
            var store = await _storeService.CreateStore(storeDto, User);
            return Ok(store);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<StoreDto>>> GetStores()
        {
            var stores = await _storeService.GetStoresByOwner(User);
            return Ok(stores);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<StoreDto>> GetStore(Guid id)
        {
            var store = await _storeService.GetStoreById(id, User);
            return Ok(store);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<StoreDto>> UpdateStore(Guid id, StoreCreateDto storeDto)
        {
            var store = await _storeService.UpdateStore(id, storeDto, User);
            return Ok(store);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteStore(Guid id)
        {
            await _storeService.DeleteStore(id, User);
            return NoContent();
        }

        // In StoresController
        [HttpGet("{id}/details")]
        public async Task<ActionResult<StoreDetailsDto>> GetStoreDetails(Guid id)
        {
            var store = await _storeService.GetStoreDetailsById(id, User);
            return Ok(store);
        }
    }
}