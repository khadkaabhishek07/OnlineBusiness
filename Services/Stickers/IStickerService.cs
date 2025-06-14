using InventoryManagement.DTOs.Items;
using System.Security.Claims;

namespace InventoryManagement.Services.Stickers
{
    public interface IStickerService
    {
        Task<byte[]> GenerateStickersPdf(Guid storeId, List<Guid> itemIds, ClaimsPrincipal user);
    }
}