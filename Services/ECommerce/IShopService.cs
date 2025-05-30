// IShopService.cs
using InventoryManagement.DTOs.Categories;
using InventoryManagement.DTOs.Items;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace InventoryManagement.Services.ECommerce
{
    public interface IShopService
    {
        Task<IEnumerable<CategoryDto>> GetShopCategoriesByStore(Guid storeId);
        Task<IEnumerable<ItemDto>> GetShopItemsByStore(Guid storeId);
        Task<IEnumerable<ItemDto>> GetShopItemsByCategory(Guid categoryId);
        Task<ItemDto> GetShopItemById(Guid id);
    }
}