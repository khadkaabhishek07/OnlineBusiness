using InventoryManagement.DTOs.Categories;
using System.Security.Claims;

namespace InventoryManagement.Services.Categories
{
    public interface ICategoryService
    {
        Task<CategoryDto> CreateCategory(CategoryCreateDto categoryDto, ClaimsPrincipal user);
        Task<IEnumerable<CategoryDto>> GetCategoriesByStore(Guid storeId, ClaimsPrincipal user);
        Task<CategoryDto> GetCategoryById(Guid id, ClaimsPrincipal user);
        Task<CategoryDto> UpdateCategory(Guid id, CategoryCreateDto categoryDto, ClaimsPrincipal user);
        Task DeleteCategory(Guid id, ClaimsPrincipal user);
    }
}