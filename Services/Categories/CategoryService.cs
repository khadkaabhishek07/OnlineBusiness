using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Categories;
using InventoryManagement.Models;
using InventoryManagement.Services.Stores;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryManagement.Services.Categories
{
    public class CategoryService : ICategoryService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<User> _userManager;
        private readonly IStoreService _storeService;

        public CategoryService(
            ApplicationDbContext context,
            IMapper mapper,
            UserManager<User> userManager,
            IStoreService storeService)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _storeService = storeService;
        }

        public async Task<CategoryDto> CreateCategory(CategoryCreateDto categoryDto, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(categoryDto.StoreId, userPrincipal);

            var category = _mapper.Map<Category>(categoryDto);
            category.IsDeleted = false; // Explicitly set to false
            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return _mapper.Map<CategoryDto>(category);
        }

        public async Task<IEnumerable<CategoryDto>> GetCategoriesByStore(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var categories = await _context.Categories
                .Where(c => c.StoreId == storeId && !c.IsDeleted) // Only non-deleted categories
                .ToListAsync();

            return _mapper.Map<IEnumerable<CategoryDto>>(categories);
        }

        public async Task<CategoryDto> GetCategoryById(Guid id, ClaimsPrincipal userPrincipal)
        {
            var category = await _context.Categories
                .Include(c => c.Store)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted); // Only if not deleted

            if (category == null)
            {
                throw new KeyNotFoundException("Category not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(category.StoreId, userPrincipal);

            return _mapper.Map<CategoryDto>(category);
        }

        public async Task<CategoryDto> UpdateCategory(Guid id, CategoryCreateDto categoryDto, ClaimsPrincipal userPrincipal)
        {
            var category = await _context.Categories
                .Include(c => c.Store)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted); // Only if not deleted

            if (category == null)
            {
                throw new KeyNotFoundException("Category not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(category.StoreId, userPrincipal);

            _mapper.Map(categoryDto, category);
            await _context.SaveChangesAsync();

            return _mapper.Map<CategoryDto>(category);
        }

        public async Task DeleteCategory(Guid id, ClaimsPrincipal userPrincipal)
        {
            var category = await _context.Categories
                .Include(c => c.Store)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted); // Only if not already deleted

            if (category == null)
            {
                throw new KeyNotFoundException("Category not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(category.StoreId, userPrincipal);

            // Soft delete instead of removing
            category.IsDeleted = true;
            await _context.SaveChangesAsync();
        }
    }
}