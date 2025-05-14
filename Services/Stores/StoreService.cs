using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Stores;
using InventoryManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryManagement.Services.Stores
{
    public class StoreService : IStoreService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<User> _userManager;

        public StoreService(
            ApplicationDbContext context,
            IMapper mapper,
            UserManager<User> userManager)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
        }

        public async Task<StoreDto> CreateStore(StoreCreateDto storeDto, ClaimsPrincipal userPrincipal)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var store = _mapper.Map<Store>(storeDto);
            store.OwnerId = user.Id;

            _context.Stores.Add(store);
            await _context.SaveChangesAsync();

            return _mapper.Map<StoreDto>(store);
        }

        public async Task<IEnumerable<StoreDto>> GetStoresByOwner(ClaimsPrincipal userPrincipal)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var stores = await _context.Stores
                .Where(s => s.OwnerId == user.Id)
                .ToListAsync();

            return _mapper.Map<IEnumerable<StoreDto>>(stores);
        }

        public async Task<StoreDto> GetStoreById(Guid id, ClaimsPrincipal userPrincipal)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.Id == id && s.OwnerId == user.Id);

            if (store == null)
            {
                throw new KeyNotFoundException("Store not found or you don't have permission to access it");
            }

            return _mapper.Map<StoreDto>(store);
        }

        public async Task<StoreDto> UpdateStore(Guid id, StoreCreateDto storeDto, ClaimsPrincipal userPrincipal)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.Id == id && s.OwnerId == user.Id);

            if (store == null)
            {
                throw new KeyNotFoundException("Store not found or you don't have permission to update it");
            }

            _mapper.Map(storeDto, store);
            store.CreatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return _mapper.Map<StoreDto>(store);
        }

        public async Task DeleteStore(Guid id, ClaimsPrincipal userPrincipal)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var store = await _context.Stores
                .FirstOrDefaultAsync(s => s.Id == id && s.OwnerId == user.Id);

            if (store == null)
            {
                throw new KeyNotFoundException("Store not found or you don't have permission to delete it");
            }

            _context.Stores.Remove(store);
            await _context.SaveChangesAsync();
        }
               

        // In StoreService
        public async Task<bool> IsStoreOwner(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            var user = await _userManager.GetUserAsync(userPrincipal);
            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            return await _context.Stores
                .AnyAsync(s => s.Id == storeId && s.OwnerId == user.Id);
        }
    }
}