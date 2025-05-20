using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Items;
using InventoryManagement.Models;
using InventoryManagement.Services.Categories;
using InventoryManagement.Services.Stores;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryManagement.Services.Items
{
    public class ItemService : IItemService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<User> _userManager;
        private readonly IStoreService _storeService;
        private readonly ICategoryService _categoryService;

        public ItemService(
            ApplicationDbContext context,
            IMapper mapper,
            UserManager<User> userManager,
            IStoreService storeService,
            ICategoryService categoryService)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _storeService = storeService;
            _categoryService = categoryService;
        }

        public async Task<ItemDto> CreateItem(ItemCreateDto itemDto, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store and category
            await _storeService.GetStoreById(itemDto.StoreId, userPrincipal);
            await _categoryService.GetCategoryById(itemDto.CategoryId, userPrincipal);

            // Check if storage location is unique within the store
            var existingItem = await _context.Items
                .FirstOrDefaultAsync(i => i.StoreId == itemDto.StoreId && i.StorageLocation == itemDto.StorageLocation);

            if (existingItem != null)
            {
                throw new InvalidOperationException("An item already exists at this storage location in the store");
            }

            // Calculate selling price based on cost price and profit margin
            var sellingPrice = itemDto.CostPrice * (1 + (itemDto.ProfitMarginPercentage / 100));

            var item = new Item
            {
                Name = itemDto.Name,
                Description = itemDto.Description,
                CostPrice = itemDto.CostPrice,
                ProfitMarginPercentage = itemDto.ProfitMarginPercentage,
                Price = Math.Round(sellingPrice, 2), // Round to 2 decimal places
                Quantity = itemDto.Quantity,
                LowStockThreshold = itemDto.LowStockThreshold,
                StorageLocation = itemDto.StorageLocation,
                CategoryId = itemDto.CategoryId,
                StoreId = itemDto.StoreId
            };

            _context.Items.Add(item);
            await _context.SaveChangesAsync();

            return _mapper.Map<ItemDto>(item);
        }

        public async Task<ItemDto> UpdateItem(Guid id, ItemUpdateDto itemDto, ClaimsPrincipal userPrincipal)
        {
            var item = await _context.Items
                .Include(i => i.Category)
                .Include(i => i.Store)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
            {
                throw new KeyNotFoundException("Item not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(item.StoreId, userPrincipal);

            // Check if new storage location is unique within the store (if changed)
            if (item.StorageLocation != itemDto.StorageLocation)
            {
                var existingItem = await _context.Items
                    .FirstOrDefaultAsync(i => i.StoreId == item.StoreId &&
                                            i.StorageLocation == itemDto.StorageLocation &&
                                            i.Id != id);

                if (existingItem != null)
                {
                    throw new InvalidOperationException("An item already exists at this storage location in the store");
                }
            }

            // Calculate new selling price if cost price or profit margin changed
            if (item.CostPrice != itemDto.CostPrice || item.ProfitMarginPercentage != itemDto.ProfitMarginPercentage)
            {
                var sellingPrice = itemDto.CostPrice * (1 + (itemDto.ProfitMarginPercentage / 100));
                item.Price = Math.Round(sellingPrice, 2);
            }

            // Update other properties
            item.Name = itemDto.Name;
            item.Description = itemDto.Description;
            item.CostPrice = itemDto.CostPrice;
            item.ProfitMarginPercentage = itemDto.ProfitMarginPercentage;
            item.Quantity = itemDto.Quantity;
            item.LowStockThreshold = itemDto.LowStockThreshold;
            item.StorageLocation = itemDto.StorageLocation;
            item.CategoryId = itemDto.CategoryId;
            item.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return _mapper.Map<ItemDto>(item);
        }
        public async Task<IEnumerable<ItemDto>> GetItemsByStore(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var items = await _context.Items
                .Where(i => i.StoreId == storeId)
                .Include(i => i.Category)
                .ToListAsync();

            return _mapper.Map<IEnumerable<ItemDto>>(items);
        }

        public async Task<IEnumerable<ItemDto>> GetItemsByCategory(Guid categoryId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the category (which verifies store ownership)
            await _categoryService.GetCategoryById(categoryId, userPrincipal);

            var items = await _context.Items
                .Where(i => i.CategoryId == categoryId)
                .Include(i => i.Category)
                .ToListAsync();

            return _mapper.Map<IEnumerable<ItemDto>>(items);
        }

        public async Task<ItemDto> GetItemById(Guid id, ClaimsPrincipal userPrincipal)
        {
            var item = await _context.Items
                .Include(i => i.Category)
                .Include(i => i.Store)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
            {
                throw new KeyNotFoundException("Item not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(item.StoreId, userPrincipal);

            return _mapper.Map<ItemDto>(item);
        }

        public async Task DeleteItem(Guid id, ClaimsPrincipal userPrincipal)
        {
            var item = await _context.Items
                .Include(i => i.Store)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (item == null)
            {
                throw new KeyNotFoundException("Item not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(item.StoreId, userPrincipal);

            _context.Items.Remove(item);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<ItemDto>> GetLowStockItems(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var items = await _context.Items
                .Where(i => i.StoreId == storeId && i.Quantity <= i.LowStockThreshold)
                .Include(i => i.Category)
                .ToListAsync();

            return _mapper.Map<IEnumerable<ItemDto>>(items);
        }

        // In ItemService.cs
        public async Task<IEnumerable<int>> GetUsedStorageLocations(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var locations = await _context.Items
                .Where(i => i.StoreId == storeId)
                .Select(i => i.StorageLocation)
                .Distinct()
                .OrderBy(l => l)
                .ToListAsync();

            return locations;
        }
    }
}