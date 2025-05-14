using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Sales;
using InventoryManagement.Models;
using InventoryManagement.Services.Items;
using InventoryManagement.Services.Stores;
using InventoryManagement.Services.Customers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryManagement.Services.Sales
{
    public class SaleService : ISaleService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly UserManager<User> _userManager;
        private readonly IStoreService _storeService;
        private readonly IItemService _itemService;
        private readonly CustomerService _customerService; // Add this

        public SaleService(
            ApplicationDbContext context,
            IMapper mapper,
            UserManager<User> userManager,
            IStoreService storeService,
            IItemService itemService,
            CustomerService customerService) // Add this
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _storeService = storeService;
            _itemService = itemService;
            _customerService = customerService; // Add this
        }

        public async Task<SaleResponseDto> CreateSale(SaleCreateDto saleDto, ClaimsPrincipal userPrincipal)
        {
            var seller = await _userManager.GetUserAsync(userPrincipal);
            if (seller == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(saleDto.StoreId, userPrincipal);

            // Get customer
            var customer = await _userManager.FindByIdAsync(saleDto.CustomerId);
            if (customer == null)
            {
                throw new KeyNotFoundException("Customer not found");
            }

            // Verify customer belongs to the store
            if (!await _customerService.IsCustomerInStoreAsync(saleDto.CustomerId, saleDto.StoreId))
            {
                throw new InvalidOperationException("The customer does not belong to this store");
            }

            // Rest of your existing CreateSale implementation remains the same
            // Create sale
            var sale = new Sale
            {
                StoreId = saleDto.StoreId,
                CustomerId = customer.Id,
                SellerId = seller.Id,
                Notes = saleDto.Notes,
                SaleDate = DateTime.UtcNow
            };

            decimal totalAmount = 0;
            var saleItems = new List<SaleItem>();

            // Process each item in the sale
            foreach (var itemDto in saleDto.Items)
            {
                // Verify the item exists and belongs to the store
                var item = await _context.Items
                    .FirstOrDefaultAsync(i => i.Id == itemDto.ItemId && i.StoreId == saleDto.StoreId);

                if (item == null)
                {
                    throw new KeyNotFoundException($"Item with ID {itemDto.ItemId} not found in store");
                }

                if (item.Quantity < itemDto.Quantity)
                {
                    throw new InvalidOperationException($"Not enough quantity available for item {item.Name}");
                }

                // Update item quantity
                item.Quantity -= itemDto.Quantity;
                item.UpdatedAt = DateTime.UtcNow;

                // Calculate prices
                var unitPrice = item.Price;
                var totalPrice = unitPrice * itemDto.Quantity;
                totalAmount += totalPrice;

                // Create sale item
                var saleItem = new SaleItem
                {
                    ItemId = item.Id,
                    Quantity = itemDto.Quantity,
                    UnitPrice = unitPrice,
                    TotalPrice = totalPrice
                };

                saleItems.Add(saleItem);
            }

            sale.TotalAmount = totalAmount;
            sale.SaleItems = saleItems;

            _context.Sales.Add(sale);
            await _context.SaveChangesAsync();

            return await GetSaleById(sale.Id, userPrincipal);
        }

        // Rest of your existing methods remain unchanged
        public async Task<IEnumerable<SaleResponseDto>> GetSalesByStore(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var sales = await _context.Sales
                .Where(s => s.StoreId == storeId)
                .Include(s => s.Customer)
                .Include(s => s.Seller)
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Item)
                .ToListAsync();

            return _mapper.Map<IEnumerable<SaleResponseDto>>(sales);
        }

        public async Task<SaleResponseDto> GetSaleById(Guid id, ClaimsPrincipal userPrincipal)
        {
            var sale = await _context.Sales
                .Include(s => s.Store)
                .Include(s => s.Customer)
                .Include(s => s.Seller)
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Item)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
            {
                throw new KeyNotFoundException("Sale not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(sale.StoreId, userPrincipal);

            return _mapper.Map<SaleResponseDto>(sale);
        }

        public async Task DeleteSale(Guid id, ClaimsPrincipal userPrincipal)
        {
            var sale = await _context.Sales
                .Include(s => s.Store)
                .Include(s => s.SaleItems)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
            {
                throw new KeyNotFoundException("Sale not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(sale.StoreId, userPrincipal);

            // Restore item quantities
            foreach (var saleItem in sale.SaleItems)
            {
                var item = await _context.Items.FindAsync(saleItem.ItemId);
                if (item != null)
                {
                    item.Quantity += saleItem.Quantity;
                    item.UpdatedAt = DateTime.UtcNow;
                }
            }

            _context.Sales.Remove(sale);
            await _context.SaveChangesAsync();
        }
    }
}