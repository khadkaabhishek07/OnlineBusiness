using InventoryManagement.DTOs.ItemImages;

namespace InventoryManagement.Services.ItemImages
{
    public interface IImageService
    {
        Task<ItemImageDto> UploadImage(IFormFile imageFile);
        Task DeleteImage(string deleteUrl);
    }
}
