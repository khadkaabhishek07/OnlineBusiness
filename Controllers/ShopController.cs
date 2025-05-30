// ShopController.cs
using InventoryManagement.DTOs.Categories;
using InventoryManagement.DTOs.Items;
using InventoryManagement.Services.ECommerce;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace InventoryManagement.Controllers
{
    [AllowAnonymous]
    [Route("api/shop")]
    [ApiController]
    public class ShopController : ControllerBase
    {
        private readonly IShopService _shopService;

        public ShopController(IShopService shopService)
        {
            _shopService = shopService;
        }

        [HttpGet("categories/{storeId}")]
        public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategoriesByStore(Guid storeId)
        {
            var categories = await _shopService.GetShopCategoriesByStore(storeId);
            return Ok(categories);
        }

        [HttpGet("items/{storeId}")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetItemsByStore(Guid storeId)
        {
            var items = await _shopService.GetShopItemsByStore(storeId);
            return Ok(items);
        }

        [HttpGet("items/category/{categoryId}")]
        public async Task<ActionResult<IEnumerable<ItemDto>>> GetItemsByCategory(Guid categoryId)
        {
            var items = await _shopService.GetShopItemsByCategory(categoryId);
            return Ok(items);
        }

        [HttpGet("item/{id}")]
        public async Task<ActionResult<ItemDto>> GetItem(Guid id)
        {
            var item = await _shopService.GetShopItemById(id);
            return Ok(item);
        }
    }
}