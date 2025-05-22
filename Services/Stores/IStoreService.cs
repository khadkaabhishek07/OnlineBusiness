using InventoryManagement.DTOs.Stores;
using System.Security.Claims;

namespace InventoryManagement.Services.Stores
{
    public interface IStoreService
    {
        Task<StoreDto> CreateStore(StoreCreateDto storeDto, ClaimsPrincipal user);
        Task<IEnumerable<StoreDto>> GetStoresByOwner(ClaimsPrincipal user);
        Task<StoreDto> GetStoreById(Guid id, ClaimsPrincipal user);
        Task<StoreDto> UpdateStore(Guid id, StoreCreateDto storeDto, ClaimsPrincipal user);
        Task DeleteStore(Guid id, ClaimsPrincipal user);
        Task<bool> IsStoreOwner(Guid storeId, ClaimsPrincipal userPrincipal);
        Task<StoreDetailsDto> GetStoreDetailsById(Guid id, ClaimsPrincipal user);

    }
}