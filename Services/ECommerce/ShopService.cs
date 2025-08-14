// ShopService.cs
using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Categories;
using InventoryManagement.DTOs.ItemImages;
using InventoryManagement.DTOs.Items;
using InventoryManagement.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.IdentityModel.Tokens;

namespace InventoryManagement.Services.ECommerce
{
    public class ShopService : IShopService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;

        public ShopService(ApplicationDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<IEnumerable<CategoryDto>> GetShopCategoriesByStore(Guid storeId)
        {
            var categories = await _context.Categories
                .Where(c => c.StoreId == storeId && !c.IsDeleted)
                .ToListAsync();

            return _mapper.Map<IEnumerable<CategoryDto>>(categories);
        }

        public async Task<IEnumerable<ItemDto>> GetShopItemsByStore(Guid storeId)
        {
            var items = await _context.Items
                .Where(i => i.StoreId == storeId && !i.IsDeleted && i.Images.Any())
                .Include(i => i.Category)
                .Include(i => i.Attributes)
                .Include(i => i.Images)
                .ToListAsync();
        
            return MapItemsToDtos(items);
        }

        public async Task<IEnumerable<ItemDto>> GetShopItemsByCategory(Guid categoryId)
        {
            var items = await _context.Items
                .Where(i => i.CategoryId == categoryId && !i.IsDeleted)
                .Include(i => i.Category)
                .Include(i => i.Attributes)
                .Include(i => i.Images)
                .ToListAsync();

            return MapItemsToDtos(items);
        }

        public async Task<ItemDto> GetShopItemById(Guid id)
        {
            var item = await _context.Items
                .Include(i => i.Category)
                .Include(i => i.Attributes)
                .Include(i => i.Images)
                .FirstOrDefaultAsync(i => i.Id == id && !i.IsDeleted);

            if (item == null)
            {
                throw new KeyNotFoundException("Item not found");
            }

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

        private IEnumerable<ItemDto> MapItemsToDtos(List<Item> items)
        {
            return items.Select(i =>
            {
                var dto = _mapper.Map<ItemDto>(i);
                dto.Attributes = i.Attributes.ToDictionary(a => a.AttributeName, a => a.AttributeValue);
                dto.Images = _mapper.Map<List<ItemImageDto>>(i.Images.OrderByDescending(img => img.IsPrimary).ThenBy(img => img.UploadedAt));
                return dto;
            });
        }
    }
}