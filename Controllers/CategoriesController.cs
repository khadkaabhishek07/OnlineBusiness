using InventoryManagement.DTOs.Categories;
using InventoryManagement.Services.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpPost]
        public async Task<ActionResult<CategoryDto>> CreateCategory(CategoryCreateDto categoryDto)
        {
            var category = await _categoryService.CreateCategory(categoryDto, User);
            return Ok(category);
        }

        [HttpGet("store/{storeId}")]
        public async Task<ActionResult<IEnumerable<CategoryDto>>> GetCategoriesByStore(Guid storeId)
        {
            var categories = await _categoryService.GetCategoriesByStore(storeId, User);
            return Ok(categories);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CategoryDto>> GetCategory(Guid id)
        {
            var category = await _categoryService.GetCategoryById(id, User);
            return Ok(category);
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<CategoryDto>> UpdateCategory(Guid id, CategoryCreateDto categoryDto)
        {
            var category = await _categoryService.UpdateCategory(id, categoryDto, User);
            return Ok(category);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(Guid id)
        {
            await _categoryService.DeleteCategory(id, User);
            return NoContent();
        }
    }
}