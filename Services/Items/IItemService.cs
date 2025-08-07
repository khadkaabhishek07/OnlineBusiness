using InventoryManagement.DTOs.Items;
using System.Security.Claims;

namespace InventoryManagement.Services.Items
{
    public interface IItemService
    {
        Task<ItemDto> CreateItem(ItemCreateDto itemDto, ClaimsPrincipal user);
        Task<IEnumerable<ItemDto>> CreateItemsInBulk(BulkItemCreateDto bulkItemDto, ClaimsPrincipal user);
        Task<IEnumerable<ItemDto>> GetItemsByStore(Guid storeId, ClaimsPrincipal userPrincipal, DateTime? fromDate = null, DateTime? toDate = null);
        Task<IEnumerable<ItemDto>> GetItemsByCategory(Guid categoryId, ClaimsPrincipal user);
        Task<ItemDto> GetItemById(Guid id, ClaimsPrincipal user);
        Task<ItemDto> UpdateItem(Guid id, ItemUpdateDto itemDto, ClaimsPrincipal user);
        Task DeleteItem(Guid id, ClaimsPrincipal user);
        Task<IEnumerable<ItemDto>> GetLowStockItems(Guid storeId, ClaimsPrincipal user);
        Task<IEnumerable<int>> GetUsedStorageLocations(Guid storeId, ClaimsPrincipal user);

        Task<IEnumerable<ItemDto>> SearchItems(
            Guid storeId,
            string searchTerm,
            string productType,
            string categoryId,
            Dictionary<string, string> attributes,
            ClaimsPrincipal user);

        Task<IEnumerable<ItemDto>> FilterItems(
            Guid storeId,
            string productType,
            string categoryId,
            Dictionary<string, string> attributes,
            ClaimsPrincipal user);

    }
}