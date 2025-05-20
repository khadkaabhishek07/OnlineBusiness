using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Sales;
using InventoryManagement.Models;
using InventoryManagement.Services.Items;
using InventoryManagement.Services.Stores;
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

        public SaleService(
            ApplicationDbContext context,
            IMapper mapper,
            UserManager<User> userManager,
            IStoreService storeService,
            IItemService itemService)
        {
            _context = context;
            _mapper = mapper;
            _userManager = userManager;
            _storeService = storeService;
            _itemService = itemService;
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
            decimal totalCost = 0; // Track total cost for potential profit analysis
            var saleItems = new List<SaleItem>();

            // Process each item in the sale
            foreach (var itemDto in saleDto.Items)
            {
                // Verify the item exists and belongs to the store
                var item = await _context.Items
                    .Include(i => i.Category)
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
                totalCost += item.CostPrice * itemDto.Quantity; // Add to total cost

                // Create sale item
                var saleItem = new SaleItem
                {
                    ItemId = item.Id,
                    Quantity = itemDto.Quantity,
                    UnitPrice = unitPrice,
                    TotalPrice = totalPrice,
                    Item = item // Ensure item is attached
                };

                saleItems.Add(saleItem);
            }

            sale.TotalAmount = totalAmount;
            sale.SaleItems = saleItems;

            _context.Sales.Add(sale);
            await _context.SaveChangesAsync();

            // Reload the sale with all included relationships
            return await GetSaleById(sale.Id, userPrincipal);
        }

        public async Task<IEnumerable<SaleResponseDto>> GetSalesByStore(Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var sales = await _context.Sales
                .Where(s => s.StoreId == storeId)
                .Include(s => s.Store)
                .Include(s => s.Customer)
                .Include(s => s.Seller)
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Item)
                        .ThenInclude(i => i.Category)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();

            return sales.Select(s => new SaleResponseDto
            {
                Id = s.Id,
                SaleDate = s.SaleDate,
                TotalAmount = s.TotalAmount,
                Notes = s.Notes,
                StoreId = s.StoreId,
                StoreName = s.Store.Name,
                CustomerId = s.CustomerId,
                CustomerName = $"{s.Customer.FirstName} {s.Customer.LastName}",
                SellerId = s.SellerId,
                SellerName = $"{s.Seller.FirstName} {s.Seller.LastName}",
                Items = s.SaleItems.Select(si => new SaleItemResponseDto
                {
                    ItemId = si.ItemId,
                    ItemName = si.Item.Name,
                    ItemDescription = si.Item.Description,
                    CategoryName = si.Item.Category?.Name,
                    Quantity = si.Quantity,
                    UnitPrice = si.UnitPrice,
                    TotalPrice = si.TotalPrice,
                    CostPrice = si.Item.CostPrice, // Add this
                    ProfitMarginPercentage = si.Item.ProfitMarginPercentage, // Add this
                    StorageLocation = si.Item.StorageLocation // Add this
                }).ToList()
            });
        }

        public async Task<SaleResponseDto> GetSaleById(Guid id, ClaimsPrincipal userPrincipal)
        {
            var sale = await _context.Sales
                .Include(s => s.Store)
                .Include(s => s.Customer)
                .Include(s => s.Seller)
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Item)
                        .ThenInclude(i => i.Category)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
            {
                throw new KeyNotFoundException("Sale not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(sale.StoreId, userPrincipal);

            return new SaleResponseDto
            {
                Id = sale.Id,
                SaleDate = sale.SaleDate,
                TotalAmount = sale.TotalAmount,
                Notes = sale.Notes,
                StoreId = sale.StoreId,
                StoreName = sale.Store.Name,
                CustomerId = sale.CustomerId,
                CustomerName = $"{sale.Customer.FirstName} {sale.Customer.LastName}",
                SellerId = sale.SellerId,
                SellerName = $"{sale.Seller.FirstName} {sale.Seller.LastName}",
                Items = sale.SaleItems.Select(si => new SaleItemResponseDto
                {
                    ItemId = si.ItemId,
                    ItemName = si.Item.Name,
                    ItemDescription = si.Item.Description,
                    CategoryName = si.Item.Category?.Name,
                    Quantity = si.Quantity,
                    UnitPrice = si.UnitPrice,
                    TotalPrice = si.TotalPrice,
                    CostPrice = si.Item.CostPrice, // Add this
                    ProfitMarginPercentage = si.Item.ProfitMarginPercentage, // Add this
                    StorageLocation = si.Item.StorageLocation // Add this
                }).ToList()
            };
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