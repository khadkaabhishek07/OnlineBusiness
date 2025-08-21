using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.ItemImages;
using InventoryManagement.DTOs.Items;
using InventoryManagement.Models;
using InventoryManagement.Services.Categories;
using InventoryManagement.Services.ItemImages;
using InventoryManagement.Services.Stores;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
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
        private readonly IImageService _imageService;

        public ItemService(
        ApplicationDbContext context,
        IMapper mapper,
        UserManager<User> userManager,
        IStoreService storeService,
        ICategoryService categoryService,
        IImageService imageService)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _storeService = storeService;
            _categoryService = categoryService;
            _imageService = imageService;
        }

        public async Task<ItemDto> CreateItem(ItemCreateDto itemDto, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store and category
            await _storeService.GetStoreById(itemDto.StoreId, userPrincipal);
            await _categoryService.GetCategoryById(itemDto.CategoryId, userPrincipal);

            // Check if storage location is unique within the store
            //var existingItem = await _context.Items
            //    .FirstOrDefaultAsync(i => i.StoreId == itemDto.StoreId && i.StorageLocation == itemDto.StorageLocation);

            //if (existingItem != null)
            //{
            //    throw new InvalidOperationException("An item already exists at this storage location in the store");
            //}

            // Calculate profit margin percentage 
            var profitMarginPercentage = (itemDto.Price - itemDto.CostPrice) / itemDto.CostPrice * 100;

            var item = new Item
            {
                Name = itemDto.Name,
                Description = itemDto.Description,
                CostPrice = itemDto.CostPrice,
                ProfitMarginPercentage = Math.Round(profitMarginPercentage, 2),
                Price = itemDto.Price,
                Quantity = itemDto.Quantity,
                LowStockThreshold = itemDto.LowStockThreshold,
                StorageLocation = itemDto.StorageLocation,
                CreatedAt = itemDto.CreatedAt,
                Supplier = itemDto.Supplier,
                Gender = itemDto.Gender,
                CategoryId = itemDto.CategoryId,
                StoreId = itemDto.StoreId,
                ProductType = itemDto.ProductType,
                IsDeleted = false
            };

            // Add attributes
            foreach (var attribute in itemDto.Attributes)
            {
                item.Attributes.Add(new ItemAttribute
                {
                    AttributeName = attribute.Key,
                    AttributeValue = attribute.Value,
                });
            }

            // Upload and add images
            if (itemDto.ImageFiles != null && itemDto.ImageFiles.Count > 0)
            {
                foreach (var imageFile in itemDto.ImageFiles)
                {
                    var imageDto = await _imageService.UploadImage(imageFile);
                    item.Images.Add(new ItemImage
                    {
                        ImageUrl = imageDto.ImageUrl,
                        ThumbnailUrl = imageDto.ThumbnailUrl,
                        DisplayUrl = imageDto.DisplayUrl,
                        DeleteUrl = imageDto.DeleteUrl,
                        IsPrimary = item.Images.Count == 0 // First image is primary
                    });
                }
            }

            _context.Items.Add(item);
            await _context.SaveChangesAsync();

            return await GetItemById(item.Id, userPrincipal);
        }
        
        public async Task<IEnumerable<ItemDto>> CreateItemsInBulk(BulkItemCreateDto bulkItemDto, ClaimsPrincipal userPrincipal)
        {
            // Validate store and category
            await _storeService.GetStoreById(bulkItemDto.BaseInfo.StoreId, userPrincipal);
            await _categoryService.GetCategoryById(bulkItemDto.BaseInfo.CategoryId, userPrincipal); // ✅ Corrected

            using var transaction = await _context.Database.BeginTransactionAsync(); // ✅ Add transaction
            try
            {
                var createdItems = new List<ItemDto>();
                // Calculate profit margin percentage
                var profitMarginPercentage = (bulkItemDto.BaseInfo.Price - bulkItemDto.BaseInfo.CostPrice) / bulkItemDto.BaseInfo.CostPrice * 100;

                // Upload shared images
                var images = new List<ItemImage>();
                if (bulkItemDto.BaseInfo.ImageFiles?.Count > 0)
                {
                    foreach (var imageFile in bulkItemDto.BaseInfo.ImageFiles)
                    {
                        var imageDto = await _imageService.UploadImage(imageFile);
                        images.Add(new ItemImage
                        {
                            ImageUrl = imageDto.ImageUrl,
                            ThumbnailUrl = imageDto.ThumbnailUrl,
                            DisplayUrl = imageDto.DisplayUrl,
                            DeleteUrl = imageDto.DeleteUrl,
                            IsPrimary = images.Count == 0
                        });
                    }
                }

                foreach (var variant in bulkItemDto.Variants)
                {
                    var item = new Item
                    {
                        Name = bulkItemDto.BaseInfo.Name,
                        Description = bulkItemDto.BaseInfo.Description,
                        CostPrice = bulkItemDto.BaseInfo.CostPrice,
                        ProfitMarginPercentage = Math.Round(profitMarginPercentage, 2),
                        Price = bulkItemDto.BaseInfo.Price,
                        Quantity = variant.Quantity,
                        LowStockThreshold = bulkItemDto.BaseInfo.LowStockThreshold,
                        StorageLocation = variant.StorageLocation,
                        CreatedAt = DateTime.UtcNow.AddTicks(createdItems.Count),
                        Supplier = bulkItemDto.BaseInfo.Supplier,
                        Gender = bulkItemDto.BaseInfo.Gender,
                        CategoryId = bulkItemDto.BaseInfo.CategoryId,
                        StoreId = bulkItemDto.BaseInfo.StoreId,
                        ProductType = bulkItemDto.BaseInfo.ProductType,
                        IsDeleted = false
                    };

                    // ✅ Validate item model
                    var validationResults = new List<ValidationResult>();
                    var isValid = Validator.TryValidateObject(item, new ValidationContext(item), validationResults, true);
                    if (!isValid)
                    {
                        throw new ValidationException(string.Join(", ", validationResults.Select(v => v.ErrorMessage)));
                    }

                    // Add variant attributes
                    foreach (var attribute in variant.Attributes)
                    {
                        item.Attributes.Add(new ItemAttribute
                        {
                            AttributeName = attribute.Key,
                            AttributeValue = attribute.Value
                        });
                    }

                    // Clone shared images
                    foreach (var image in images)
                    {
                        item.Images.Add(new ItemImage
                        {
                            ImageUrl = image.ImageUrl,
                            ThumbnailUrl = image.ThumbnailUrl,
                            DisplayUrl = image.DisplayUrl,
                            DeleteUrl = image.DeleteUrl,
                            IsPrimary = item.Images.Count == 0
                        });
                    }

                    _context.Items.Add(item);
                    await _context.SaveChangesAsync(); // Save one at a time (safe for now)

                    var createdItem = await GetItemById(item.Id, userPrincipal);
                    if (createdItem == null)
                        throw new Exception("Failed to retrieve created item");

                    createdItems.Add(createdItem);
                }

                await transaction.CommitAsync(); // ✅ Commit all changes
                return createdItems;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Console.WriteLine($"Error creating bulk items: {ex.Message}");
                throw;
            }
        }

        public async Task<ItemDto> UpdateItem(Guid id, ItemUpdateDto itemDto, ClaimsPrincipal userPrincipal)
        {
            var item = await _context.Items
                .Include(i => i.Category)
                .Include(i => i.Store)
                .Include(i => i.Attributes)
                .Include(i => i.Images)
                .FirstOrDefaultAsync(i => i.Id == id && !i.IsDeleted); // Only if not deleted

            if (item == null)
            {
                throw new KeyNotFoundException("Item not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(item.StoreId, userPrincipal);

            // Check if new storage location is unique
            //if (item.StorageLocation != itemDto.StorageLocation)
            //{
            //    var existingItem = await _context.Items
            //        .FirstOrDefaultAsync(i => i.StoreId == item.StoreId &&
            //                                i.StorageLocation == itemDto.StorageLocation &&
            //                                i.Id != id);

            //    if (existingItem != null)
            //    {
            //        throw new InvalidOperationException("An item already exists at this storage location in the store");
            //    }
            //}

            // Calculate new profit margin percentage if price or cost price changed
            if (item.CostPrice != itemDto.CostPrice || item.Price != itemDto.Price)
            {
                var profitMarginPercentage = (itemDto.Price - itemDto.CostPrice) / itemDto.CostPrice * 100;
                item.ProfitMarginPercentage = Math.Round(profitMarginPercentage, 2);
            }

            // Update properties
            item.Name = itemDto.Name;
            item.Description = itemDto.Description;
            item.CostPrice = itemDto.CostPrice;
            item.Price = itemDto.Price;
            item.Quantity = itemDto.Quantity;
            item.LowStockThreshold = itemDto.LowStockThreshold;
            item.StorageLocation = itemDto.StorageLocation;
            item.Supplier = itemDto.Supplier;
            item.Gender = itemDto.Gender;
            item.CategoryId = itemDto.CategoryId;
            item.ProductType = itemDto.ProductType;
            item.UpdatedAt = DateTime.UtcNow;

            // Update attributes
            _context.ItemAttributes.RemoveRange(item.Attributes);
            foreach (var attribute in itemDto.Attributes)
            {
                item.Attributes.Add(new ItemAttribute
                {
                    AttributeName = attribute.Key,
                    AttributeValue = attribute.Value
                });
            }

            // Handle image deletions
            if (itemDto.ImagesToDelete != null && itemDto.ImagesToDelete.Count > 0)
            {
                var imagesToDelete = item.Images.Where(i => itemDto.ImagesToDelete.Contains(i.Id)).ToList();
                foreach (var image in imagesToDelete)
                {
                    try
                    {
                        await _imageService.DeleteImage(image.DeleteUrl);
                    }
                    catch
                    {
                        // Log error but continue with deletion
                    }
                    _context.ItemImages.Remove(image);
                }

                // If we deleted the primary image, set a new one
                if (imagesToDelete.Any(i => i.IsPrimary) && item.Images.Count > imagesToDelete.Count)
                {
                    var newPrimary = item.Images.First(i => !imagesToDelete.Contains(i));
                    newPrimary.IsPrimary = true;
                }
            }

            // Upload and add new images
            if (itemDto.ImageFiles != null && itemDto.ImageFiles.Count > 0)
            {
                foreach (var imageFile in itemDto.ImageFiles)
                {
                    var imageDto = await _imageService.UploadImage(imageFile);
                    item.Images.Add(new ItemImage
                    {
                        ImageUrl = imageDto.ImageUrl,
                        ThumbnailUrl = imageDto.ThumbnailUrl,
                        DisplayUrl = imageDto.DisplayUrl,
                        DeleteUrl = imageDto.DeleteUrl,
                        IsPrimary = item.Images.Count == 0 // Only primary if no other images
                    });
                }
            }

            await _context.SaveChangesAsync();

            return await GetItemById(item.Id, userPrincipal);
        }

        public async Task<ItemDto> GetItemById(Guid id, ClaimsPrincipal userPrincipal)
        {
            var item = await _context.Items
                .Include(i => i.Category)
                .Include(i => i.Store)
                .Include(i => i.Attributes)
                .Include(i => i.Images)
                .FirstOrDefaultAsync(i => i.Id == id && !i.IsDeleted); // Only if not deleted

            if (item == null)
            {
                throw new KeyNotFoundException("Item not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(item.StoreId, userPrincipal);

            var itemDto = _mapper.Map<ItemDto>(item);

            // Map attributes to dictionary
            foreach (var attribute in item.Attributes)
            {
                itemDto.Attributes[attribute.AttributeName] = attribute.AttributeValue;
            }

            // Map images
            itemDto.Images = _mapper.Map<List<ItemImageDto>>(item.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.UploadedAt));

            return itemDto;
        }

        public async Task<IEnumerable<ItemDto>> GetItemsByStore(
            Guid storeId, 
            ClaimsPrincipal userPrincipal,
            DateTime? fromDate = null, 
            DateTime? toDate = null)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var query = _context.Items
                .Where(i => i.StoreId == storeId && !i.IsDeleted); // Only non-deleted items

            // Apply date filtering if dates are provided
            if (fromDate.HasValue && toDate.HasValue)
            {
                var from = fromDate.Value.AddHours(-5).AddMinutes(-45);
                var to = toDate.Value.AddHours(-5).AddMinutes(-45);

                query = query.Where(i => i.CreatedAt >= from && i.CreatedAt <= to);
            }
            else if (fromDate.HasValue)
            {
                var from = fromDate.Value.AddHours(-5).AddMinutes(-45);
                query = query.Where(i => i.CreatedAt >= from);
            }
            else if (toDate.HasValue)
            {
                var to = toDate.Value.AddHours(-5).AddMinutes(-45);
                query = query.Where(i => i.CreatedAt <= to);
            }

            var items = await query
                .Include(i => i.Category)
                .Include(i => i.Attributes)
                .Include(i => i.Images)
                .OrderBy(i => i.CreatedAt)
                .ToListAsync();

            return _mapper.Map<IEnumerable<ItemDto>>(items);
        }

        public async Task<IEnumerable<ItemDto>> GetItemsByCategory(Guid categoryId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the category (which verifies store ownership)
            await _categoryService.GetCategoryById(categoryId, userPrincipal);

            var items = await _context.Items
                .Where(i => i.CategoryId == categoryId && !i.IsDeleted) // Only non-deleted items
                .Include(i => i.Category)
                .Include(i => i.Attributes)
                .Include(i => i.Images)
                .ToListAsync();

            return _mapper.Map<IEnumerable<ItemDto>>(items);
        }

        public async Task DeleteItem(Guid id, ClaimsPrincipal userPrincipal)
        {
            var item = await _context.Items
                .Include(i => i.Store)
                .FirstOrDefaultAsync(i => i.Id == id && !i.IsDeleted); // Only if not already deleted

            if (item == null)
            {
                throw new KeyNotFoundException("Item not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(item.StoreId, userPrincipal);

            // Soft delete instead of removing
            item.IsDeleted = true;
            item.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<ItemDto>> GetLowStockItems(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var items = await _context.Items
                .Where(i => i.StoreId == storeId && 
                          i.Quantity <= i.LowStockThreshold &&
                          !i.IsDeleted) // Only non-deleted items
                .Include(i => i.Category)
                .ToListAsync();

            return _mapper.Map<IEnumerable<ItemDto>>(items);
        }

        public async Task<IEnumerable<int>> GetUsedStorageLocations(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var locations = await _context.Items
                .Where(i => i.StoreId == storeId && !i.IsDeleted) // Only non-deleted items
                .Select(i => i.StorageLocation)
                .Distinct()
                .OrderBy(l => l)
                .ToListAsync();

            return locations;
        }

        public async Task<IEnumerable<ItemDto>> SearchItems(
            Guid storeId,
            string searchTerm,
            string productType,
            string categoryId,
            Dictionary<string, string> attributes,
            ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var query = _context.Items
                .Include(i => i.Category)
                .Include(i => i.Attributes)
                .Where(i => i.StoreId == storeId && !i.IsDeleted); // Only non-deleted items

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(i =>
                    i.Name.Contains(searchTerm) ||
                    i.Description.Contains(searchTerm));
            }

            if (!string.IsNullOrEmpty(productType))
            {
                query = query.Where(i => i.ProductType == productType);
            }

            if (!string.IsNullOrEmpty(categoryId) && Guid.TryParse(categoryId, out var categoryGuid))
            {
                query = query.Where(i => i.CategoryId == categoryGuid);
            }

            if (attributes != null && attributes.Any())
            {
                foreach (var attribute in attributes)
                {
                    var attrName = attribute.Key;
                    var attrValue = attribute.Value;

                    query = query.Where(i => i.Attributes
                        .Any(a => a.AttributeName == attrName &&
                                 (attrValue == null || a.AttributeValue.Contains(attrValue))));
                }
            }

            var items = await query.ToListAsync();
            return items.Select(i =>
            {
                var dto = _mapper.Map<ItemDto>(i);
                dto.Attributes = i.Attributes.ToDictionary(a => a.AttributeName, a => a.AttributeValue);
                return dto;
            });
        }

        public async Task<IEnumerable<ItemDto>> FilterItems(
            Guid storeId,
            string productType,
            string categoryId,
            Dictionary<string, string> attributes,
            ClaimsPrincipal userPrincipal)
        {
            return await SearchItems(storeId, null, productType, categoryId, attributes, userPrincipal);
        }
    }
}