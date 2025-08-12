using AutoMapper;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Sales;
using InventoryManagement.Models;
using InventoryManagement.Services.Items;
using InventoryManagement.Services.Stores;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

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
            // Validate seller/user
            var seller = await _userManager.GetUserAsync(userPrincipal);
            if (seller == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(saleDto.StoreId, userPrincipal);

            // Validate customer exists
            var customer = await _userManager.FindByIdAsync(saleDto.CustomerId);
            if (customer == null)
            {
                throw new KeyNotFoundException("Customer not found");
            }

            // Validate items
            if (saleDto.Items == null || saleDto.Items.Count == 0)
            {
                throw new InvalidOperationException("Sale must contain at least one item");
            }

            // Validate discount
            if (saleDto.DiscountType != DiscountType.None)
            {
                if (saleDto.DiscountValue <= 0)
                {
                    throw new InvalidOperationException("Discount value must be positive");
                }

                if (saleDto.DiscountType == DiscountType.Percentage && saleDto.DiscountValue > 100)
                {
                    throw new InvalidOperationException("Discount percentage cannot exceed 100%");
                }
            }

            // Create sale object
            var sale = new Sale
            {
                StoreId = saleDto.StoreId,
                CustomerId = customer.Id,
                SellerId = seller.Id,
                Notes = saleDto.Notes,
                SaleDate = saleDto.SaleDate ?? DateTime.UtcNow,
                DiscountType = saleDto.DiscountType,
                DiscountValue = saleDto.DiscountValue,
                PaymentMethod = saleDto.PaymentMethod
            };

            decimal totalAmount = 0;
            decimal totalCost = 0;
            var saleItems = new List<SaleItem>();
            var processedItemIds = new HashSet<Guid>();

            // Process each item in the sale
            foreach (var itemDto in saleDto.Items)
            {
                // Check for duplicate items in the same sale
                if (processedItemIds.Contains(itemDto.ItemId))
                {
                    throw new InvalidOperationException($"Duplicate item found in sale: {itemDto.ItemId}");
                }
                processedItemIds.Add(itemDto.ItemId);

                // Verify the item exists and belongs to the store
                var item = await _context.Items
                    .Include(i => i.Category)
                    .FirstOrDefaultAsync(i => i.Id == itemDto.ItemId && i.StoreId == saleDto.StoreId);

                if (item == null)
                {
                    throw new KeyNotFoundException($"Item with ID {itemDto.ItemId} not found in store");
                }

                // Validate quantity
                if (itemDto.Quantity <= 0)
                {
                    throw new InvalidOperationException($"Quantity must be positive for item {item.Name}");
                }

                if (item.Quantity < itemDto.Quantity)
                {
                    throw new InvalidOperationException($"Not enough quantity available for item {item.Name}. Available: {item.Quantity}, Requested: {itemDto.Quantity}");
                }

                // Update item quantity
                item.Quantity -= itemDto.Quantity;
                item.UpdatedAt = DateTime.UtcNow;

                // Calculate prices
                var unitPrice = item.Price;
                var totalPrice = unitPrice * itemDto.Quantity;
                totalAmount += totalPrice;
                totalCost += item.CostPrice * itemDto.Quantity;

                // Create sale item
                var saleItem = new SaleItem
                {
                    ItemId = item.Id,
                    Quantity = itemDto.Quantity,
                    UnitPrice = unitPrice,
                    TotalPrice = totalPrice,
                    Item = item
                };

                saleItems.Add(saleItem);
            }

            // Calculate discount
            decimal discountAmount = 0;
            if (saleDto.DiscountType == DiscountType.Percentage)
            {
                discountAmount = totalAmount * (saleDto.DiscountValue / 100m);
            }
            else if (saleDto.DiscountType == DiscountType.FixedAmount)
            {
                if (saleDto.DiscountValue > totalAmount)
                {
                    throw new InvalidOperationException($"Discount amount ({saleDto.DiscountValue}) cannot exceed total amount ({totalAmount})");
                }
                discountAmount = saleDto.DiscountValue;
            }

            // Set final amounts
            sale.TotalAmount = totalAmount;
            sale.DiscountAmount = discountAmount;
            sale.DiscountedTotalPrice = totalAmount - discountAmount;
            sale.SaleItems = saleItems;

            // Save to database
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.Sales.Add(sale);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // Return the complete sale details
            return await GetSaleById(sale.Id, userPrincipal);
        }

        public async Task<IEnumerable<SaleResponseDto>> GetSalesByStore(
        Guid storeId, 
        ClaimsPrincipal userPrincipal,
        DateTime? date = null)
        {
            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            var query = _context.Sales
                .Where(s => s.StoreId == storeId);

            // Apply date filtering if date is provided
            if (date.HasValue)
            {
                // Filter sales for the specific date (whole day)
                var startDate = date.Value.Date;
                var endDate = startDate.AddDays(1);
                query = query.Where(s => s.SaleDate >= startDate && s.SaleDate < endDate);
            }

            var sales = await query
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
                DiscountedTotalPrice = s.DiscountedTotalPrice,
                DiscountAmount = s.DiscountAmount,
                DiscountType = s.DiscountType,
                DiscountValue = s.DiscountValue,
                Notes = s.Notes,
                StoreId = s.StoreId,
                StoreName = s.Store.Name,
                CustomerId = s.CustomerId,
                CustomerName = $"{s.Customer.FirstName} {s.Customer.LastName}",
                CustomerPhone = s.Customer.PhoneNumber,
                SellerId = s.SellerId,
                SellerName = $"{s.Seller.FirstName} {s.Seller.LastName}",
                PaymentMethod = s.PaymentMethod,
                Items = s.SaleItems.Select(si => new SaleItemResponseDto
                {
                    ItemId = si.ItemId,
                    ItemName = si.Item.Name,
                    ItemDescription = si.Item.Description,
                    CategoryName = si.Item.Category?.Name,
                    Quantity = si.Quantity,
                    UnitPrice = si.UnitPrice,
                    TotalPrice = si.TotalPrice,
                    CostPrice = si.Item.CostPrice,
                    ProfitMarginPercentage = si.Item.ProfitMarginPercentage,
                    StorageLocation = si.Item.StorageLocation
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
                DiscountedTotalPrice = sale.DiscountedTotalPrice,
                DiscountAmount = sale.DiscountAmount,
                DiscountType = sale.DiscountType,
                DiscountValue = sale.DiscountValue,
                Notes = sale.Notes,
                StoreId = sale.StoreId,
                StoreName = sale.Store.Name,
                StoreAddress = sale.Store.Address,
                StorePAN = sale.Store.PAN,
                StorePhone = sale.Store.Phone,
                CustomerId = sale.CustomerId,
                CustomerName = $"{sale.Customer.FirstName} {sale.Customer.LastName}",
                CustomerAddress = sale.Customer.Address,
                CustomerPhone = sale.Customer.PhoneNumber,
                SellerId = sale.SellerId,
                SellerName = $"{sale.Seller.FirstName} {sale.Seller.LastName}",
                PaymentMethod = sale.PaymentMethod,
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

        // In SaleService.cs
        public async Task<CustomerTransactionHistoryDto> GetCustomerTransactionHistory(string customerId, Guid storeId, ClaimsPrincipal userPrincipal)
        {
            // Get customer
            var customer = await _userManager.FindByIdAsync(customerId);
            if (customer == null)
            {
                throw new KeyNotFoundException("Customer not found");
            }

            // Verify the user owns the store
            await _storeService.GetStoreById(storeId, userPrincipal);

            // Get sales for this customer in the specified store only
            var sales = await _context.Sales
                .Where(s => s.CustomerId == customerId && s.StoreId == storeId)
                .Include(s => s.Store)
                .Include(s => s.Seller)
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Item)
                        .ThenInclude(i => i.Category)
                .OrderByDescending(s => s.SaleDate)
                .ToListAsync();

            var totalAmountSpent = sales.Sum(s => s.TotalAmount);

            return new CustomerTransactionHistoryDto
            {
                CustomerId = customer.Id,
                CustomerName = $"{customer.FirstName} {customer.LastName}",
                TotalAmountSpent = totalAmountSpent,
                Purchases = sales.Select(s => new CustomerPurchaseDto
                {
                    SaleId = s.Id,
                    SaleDate = s.SaleDate,
                    StoreId = s.StoreId,
                    StoreName = s.Store.Name,
                    TotalAmount = s.TotalAmount,
                    DiscountedTotalPrice = s.DiscountedTotalPrice,
                    DiscountAmount = s.DiscountAmount,
                    DiscountType = s.DiscountType,
                    DiscountValue = s.DiscountValue,
                    Items = s.SaleItems.Select(si => new SaleItemResponseDto
                    {
                        ItemId = si.ItemId,
                        ItemName = si.Item.Name,
                        ItemDescription = si.Item.Description,
                        CategoryName = si.Item.Category?.Name,
                        Quantity = si.Quantity,
                        UnitPrice = si.UnitPrice,
                        TotalPrice = si.TotalPrice,
                        CostPrice = si.Item.CostPrice,
                        ProfitMarginPercentage = si.Item.ProfitMarginPercentage,
                        StorageLocation = si.Item.StorageLocation
                    }).ToList()
                }).ToList()
            };
        }
        
        public async Task<byte[]> GenerateBillPdf(Guid saleId, ClaimsPrincipal userPrincipal)
        {
            var sale = await GetSaleById(saleId, userPrincipal);
            string amountInWords = NumberToWordsConverter.ConvertToWords(sale.DiscountedTotalPrice);

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    // Store Information Header
                    page.Header()
                        .Column(column =>
                        {
                            column.Spacing(5);
                            
                            // Store Address and Contact
                            column.Item().Text(text =>
                            {
                                text.Line(sale.StoreName).SemiBold().FontSize(14);
                                text.Line(sale.StoreAddress);
                                text.Line($"Phone: {sale.StorePhone}");
                            });
                            
                            // Invoice Title
                            column.Item().PaddingTop(10).AlignCenter()
                                .Text("SALES INVOICE")
                                .SemiBold().FontSize(20).FontColor(Colors.Blue.Medium);
                            
                            // PAN Number
                            column.Item().AlignLeft()
                                .Text($"PAN No: {sale.StorePAN}");
                        });

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);

                            // Invoice Details 
                            column.Item().Row(row =>
                            {
                                // Left-aligned info
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item().Text(text =>
                                    {
                                        text.Span("Customer: ").NormalWeight();
                                        text.Span(sale.CustomerName).Bold();
                                    });

                                    if (!string.IsNullOrEmpty(sale.CustomerAddress))
                                    {
                                        col.Item().Text(text =>
                                        {
                                            text.Span("Address: ").NormalWeight();
                                            text.Span(sale.CustomerAddress).Bold();
                                        });
                                    }

                                    col.Item().Text(text =>
                                    {
                                        text.Span("Seller: ").NormalWeight();
                                        text.Span(sale.SellerName).Bold();
                                    });
                                });


                                // Right-aligned info
                                row.RelativeItem().AlignRight().Column(col =>
                                {
                                    col.Item().Text(text =>
                                    {
                                        text.Span("Invoice #: ").NormalWeight();
                                        text.Span(sale.Id.ToString().Substring(24)).Bold();
                                    });
                                    col.Item().Text(text =>
                                    {
                                        text.Span("Date: ").NormalWeight();
                                        text.Span(sale.SaleDate.AddHours(5).AddMinutes(45).ToString("dd/MM/yyyy HH:mm")).Bold();
                                    });
                                    col.Item().Text(text =>
                                    {
                                        text.Span("Payment Method: ").NormalWeight();
                                        text.Span(sale.PaymentMethod.ToString()).Bold();
                                    });
                                });
                            });


                            // Items Table
                            column.Item().PaddingTop(15).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3);  // Item
                                    columns.RelativeColumn(1);  // Qty
                                    columns.RelativeColumn(1.5f); // Unit Price
                                    columns.RelativeColumn(1.5f); // Total
                                    // Removed Location column
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Element(CellStyle).Text("Item");
                                    header.Cell().Element(CellStyle).AlignRight().Text("Qty");
                                    header.Cell().Element(CellStyle).AlignRight().Text("Unit Price");
                                    header.Cell().Element(CellStyle).AlignRight().Text("Total");

                                    static IContainer CellStyle(IContainer container)
                                    {
                                        return container
                                            .Background(Colors.Grey.Lighten2)
                                            .Padding(5);
                                    }
                                });

                                foreach (var item in sale.Items)
                                {
                                    table.Cell().Element(CellStyle).Text(item.ItemName);
                                    table.Cell().Element(CellStyle).AlignRight().Text(item.Quantity.ToString());
                                    table.Cell().Element(CellStyle).AlignRight().Text($"NPR {item.UnitPrice:N2}");
                                    table.Cell().Element(CellStyle).AlignRight().Text($"NPR {item.TotalPrice:N2}");

                                    static IContainer CellStyle(IContainer container)
                                    {
                                        return container
                                            .BorderBottom(1)
                                            .BorderColor(Colors.Grey.Lighten2)
                                            .Padding(5);
                                    }
                                }
                            });

                            // Totals
                            column.Item().AlignRight().PaddingTop(10).Width(200).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                });

                                table.Cell().Text("Subtotal:").SemiBold();
                                table.Cell().AlignRight().Text($"NPR {sale.TotalAmount:N2}");

                                if (sale.DiscountType != DiscountType.None)
                                {
                                    string discountText = sale.DiscountType == DiscountType.Percentage
                                        ? $"Discount ({sale.DiscountValue}%):"
                                        : "Discount:";

                                    table.Cell().Text(discountText).SemiBold();
                                    table.Cell().AlignRight().Text($"NPR {sale.DiscountAmount:N2}");
                                }

                                table.Cell().Text("Total:").SemiBold().FontSize(14);
                                table.Cell().AlignRight().Text($"NPR {sale.DiscountedTotalPrice:N2}").SemiBold().FontSize(14);
                            });
                            
                            // Add amount in words
                            column.Item().PaddingTop(5).Text(text =>
                            {
                                text.Span("In words: ").SemiBold();
                                text.Span(amountInWords);
                            });

                            // Notes
                            if (!string.IsNullOrEmpty(sale.Notes))
                            {
                                column.Item().PaddingTop(10).Text("Notes:").SemiBold();
                                column.Item().Text(sale.Notes);
                            }
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x => x.Span("Thank you for your business!").Italic());
                });
            });

            return document.GeneratePdf();
        }

        public async Task<byte[]> GenerateSalesReportPdf(DateTime fromDate, DateTime toDate, Guid storeId, ClaimsPrincipal userPrincipal)
        {
            await _storeService.GetStoreById(storeId, userPrincipal);

            var sales = await _context.Sales
                .Where(s => s.StoreId == storeId && s.SaleDate >= fromDate && s.SaleDate <= toDate)
                .Include(s => s.Store)
                .Include(s => s.Customer)
                .Include(s => s.Seller)
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Item)
                .OrderBy(s => s.SaleDate)
                .ToListAsync();

            if (!sales.Any())
                throw new InvalidOperationException("No sales found for the selected period");

            var totalSales = sales.Sum(s => s.DiscountedTotalPrice);
            var totalItems = sales.Sum(s => s.SaleItems.Sum(i => i.Quantity));
            var totalCost = sales.Sum(s => s.SaleItems.Sum(i => i.Item.CostPrice * i.Quantity));
            var totalProfit = totalSales - totalCost;
            var profitMargin = totalSales > 0 ? (totalProfit / totalSales) * 100 : 0;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Header()
                        .AlignCenter()
                        .Text("SALES REPORT")
                        .SemiBold().FontSize(20).FontColor(Colors.Blue.Medium);

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);

                            column.Item().AlignCenter().Text($"Period: {fromDate:dd/MM/yyyy} to {toDate:dd/MM/yyyy}");
                            column.Item().Text($"Store: {sales.First().Store.Name}");
                            column.Item().Text($"Generated on: {DateTime.Now:dd/MM/yyyy HH:mm}").FontColor(Colors.Grey.Medium);

                            column.Item().PaddingTop(15).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(1.5f);
                                    columns.RelativeColumn(1);
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Element(CellStyle).Text("Date");
                                    header.Cell().Element(CellStyle).Text("Invoice #");
                                    header.Cell().Element(CellStyle).Text("Customer");
                                    header.Cell().Element(CellStyle).Text("Payment");
                                    header.Cell().Element(CellStyle).AlignRight().Text("Amount");
                                    header.Cell().Element(CellStyle).AlignCenter().Text("Items");

                                    static IContainer CellStyle(IContainer container)
                                    {
                                        return container
                                            .Background(Colors.Grey.Lighten2)
                                            .Padding(5);
                                    }
                                });

                                foreach (var sale in sales)
                                {
                                    table.Cell().Element(CellStyle).Text(sale.SaleDate.ToString("dd/MM/yyyy"));
                                    table.Cell().Element(CellStyle).Text(sale.Id.ToString().Substring(0, 8));
                                    table.Cell().Element(CellStyle).Text($"{sale.Customer.FirstName} {sale.Customer.LastName}");
                                    table.Cell().Element(CellStyle).Text(sale.PaymentMethod.ToString());
                                    table.Cell().Element(CellStyle).AlignRight().Text($"NPR {sale.DiscountedTotalPrice:N2}");
                                    table.Cell().Element(CellStyle).AlignCenter().Text(sale.SaleItems.Sum(i => i.Quantity).ToString());

                                    static IContainer CellStyle(IContainer container)
                                    {
                                        return container
                                            .BorderBottom(1)
                                            .BorderColor(Colors.Grey.Lighten2)
                                            .Padding(5);
                                    }
                                }
                            });

                            column.Item().PaddingTop(20).Text("Financial Summary").SemiBold().FontSize(14);
                            column.Item().PaddingTop(5).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(1);
                                });

                                table.Cell().Text("Total Sales:").SemiBold();
                                table.Cell().AlignRight().Text($"NPR {totalSales:N2}");

                                table.Cell().Text("Total Items Sold:").SemiBold();
                                table.Cell().AlignRight().Text(totalItems.ToString());

                                table.Cell().Text("Total Cost:").SemiBold();
                                table.Cell().AlignRight().Text($"NPR {totalCost:N2}");

                                table.Cell().Text("Total Profit:").SemiBold().FontColor(Colors.Green.Darken3);
                                table.Cell().AlignRight().Text($"NPR {totalProfit:N2}").FontColor(Colors.Green.Darken3);

                                table.Cell().Text("Profit Margin:").SemiBold();
                                table.Cell().AlignRight().Text($"{profitMargin:F2}%");
                            });
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(x =>
                        {
                            x.Span("Confidential - For internal use only").Italic().FontColor(Colors.Grey.Medium);
                        });
                });
            });

            return document.GeneratePdf();
        }
        
        public async Task<SaleResponseDto> UpdateSale(Guid saleId, SaleUpdateDto saleDto, ClaimsPrincipal userPrincipal)
        {
            var sale = await _context.Sales
                .Include(s => s.Store)
                .Include(s => s.Customer)
                .Include(s => s.Seller)
                .Include(s => s.SaleItems)
                    .ThenInclude(si => si.Item)
                .FirstOrDefaultAsync(s => s.Id == saleId);

            if (sale == null) throw new KeyNotFoundException("Sale not found");

            await _storeService.GetStoreById(sale.StoreId, userPrincipal);

            if (saleDto.Items == null)
                saleDto.Items = new List<SaleItemUpdateDto>();

            // Validate discount
            if (saleDto.DiscountType != DiscountType.None)
            {
                if (saleDto.DiscountValue <= 0)
                    throw new InvalidOperationException("Discount value must be positive");
                if (saleDto.DiscountType == DiscountType.Percentage && saleDto.DiscountValue > 100)
                    throw new InvalidOperationException("Discount percentage cannot exceed 100%");
            }

            // Create dictionary for existing sale items (ItemId -> SaleItem)
            var existingSaleItems = sale.SaleItems.ToDictionary(si => si.ItemId);

            // Track exchange items to add later
            var exchangeItemsToAdd = new List<SaleItem>();

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // VALIDATION PASS
                foreach (var updateItem in saleDto.Items)
                {
                    var existsInSale = existingSaleItems.TryGetValue(updateItem.ItemId, out var existingSaleItem);

                    var item = await _context.Items.FindAsync(updateItem.ItemId);
                    if (item == null)
                        throw new KeyNotFoundException($"Item with ID {updateItem.ItemId} not found");

                    if (updateItem.NewQuantity < 0)
                        throw new InvalidOperationException($"Quantity cannot be negative for item {item.Name}");

                    int quantityChange = existsInSale ? updateItem.NewQuantity - existingSaleItem.Quantity : updateItem.NewQuantity;

                    if (quantityChange > 0 && item.Quantity < quantityChange)
                        throw new InvalidOperationException($"Not enough stock for item {item.Name}. Available: {item.Quantity}, Requested additional: {quantityChange}");

                    if (updateItem.ExchangeItemId.HasValue && updateItem.ExchangeQuantity.HasValue)
                    {
                        if (updateItem.ExchangeQuantity <= 0)
                            throw new InvalidOperationException("Exchange quantity must be positive");

                        var exchangeItem = await _context.Items.FindAsync(updateItem.ExchangeItemId.Value);
                        if (exchangeItem == null)
                            throw new KeyNotFoundException($"Exchange item with ID {updateItem.ExchangeItemId} not found");

                        if (exchangeItem.Quantity < updateItem.ExchangeQuantity)
                            throw new InvalidOperationException($"Not enough stock for exchange item {exchangeItem.Name}. Available: {exchangeItem.Quantity}, Requested: {updateItem.ExchangeQuantity}");

                        // Prepare exchange item to add after validation
                        exchangeItemsToAdd.Add(new SaleItem
                        {
                            ItemId = exchangeItem.Id,
                            Quantity = updateItem.ExchangeQuantity.Value,
                            UnitPrice = exchangeItem.Price,
                            TotalPrice = exchangeItem.Price * updateItem.ExchangeQuantity.Value,
                            SaleId = sale.Id
                        });
                    }
                }

                // UPDATE PASS
                foreach (var updateItem in saleDto.Items)
                {
                    var existsInSale = existingSaleItems.TryGetValue(updateItem.ItemId, out var existingSaleItem);
                    var item = await _context.Items.FindAsync(updateItem.ItemId);

                    if (existsInSale)
                    {
                        int quantityChange = updateItem.NewQuantity - existingSaleItem.Quantity;

                        if (quantityChange < 0)
                        {
                            // Returning items: increase stock
                            item.Quantity += (-quantityChange);
                            item.UpdatedAt = DateTime.UtcNow;

                            if (updateItem.NewQuantity == 0)
                            {
                                // Remove SaleItem if quantity zero
                                _context.SaleItems.Remove(existingSaleItem);
                            }
                            else
                            {
                                existingSaleItem.Quantity = updateItem.NewQuantity;
                                existingSaleItem.TotalPrice = existingSaleItem.UnitPrice * updateItem.NewQuantity;
                            }
                        }
                        else if (quantityChange > 0)
                        {
                            // Increasing quantity: reduce stock
                            item.Quantity -= quantityChange;
                            item.UpdatedAt = DateTime.UtcNow;

                            existingSaleItem.Quantity = updateItem.NewQuantity;
                            existingSaleItem.TotalPrice = existingSaleItem.UnitPrice * updateItem.NewQuantity;
                        }
                        else
                        {
                            // Quantity unchanged, do nothing
                        }
                    }
                    else
                    {
                        // New item added to sale (not existing before)

                        if (updateItem.NewQuantity > 0)
                        {
                            item.Quantity -= updateItem.NewQuantity;
                            item.UpdatedAt = DateTime.UtcNow;

                            // Check if this item already exists as exchange or added item in sale to prevent duplicate SaleItems
                            var existingSaleItemForNew = sale.SaleItems.FirstOrDefault(si => si.ItemId == updateItem.ItemId);
                            if (existingSaleItemForNew != null)
                            {
                                // Update existing sale item quantity
                                existingSaleItemForNew.Quantity += updateItem.NewQuantity;
                                existingSaleItemForNew.TotalPrice = existingSaleItemForNew.UnitPrice * existingSaleItemForNew.Quantity;
                            }
                            else
                            {
                                // Add new sale item
                                var newSaleItem = new SaleItem
                                {
                                    ItemId = updateItem.ItemId,
                                    Quantity = updateItem.NewQuantity,
                                    UnitPrice = item.Price,
                                    TotalPrice = item.Price * updateItem.NewQuantity,
                                    SaleId = sale.Id
                                };
                                _context.SaleItems.Add(newSaleItem);
                            }
                        }
                    }
                }

                // Add exchange items collected earlier, merging if item already exists in sale
                foreach (var exchangeItem in exchangeItemsToAdd)
                {
                    var exchangeEntity = await _context.Items.FindAsync(exchangeItem.ItemId);
                    exchangeEntity.Quantity -= exchangeItem.Quantity;
                    exchangeEntity.UpdatedAt = DateTime.UtcNow;

                    // Check if SaleItem already exists for this exchange item
                    var existingSaleItem = sale.SaleItems.FirstOrDefault(si => si.ItemId == exchangeItem.ItemId);
                    if (existingSaleItem != null)
                    {
                        existingSaleItem.Quantity += exchangeItem.Quantity;
                        existingSaleItem.TotalPrice = existingSaleItem.UnitPrice * existingSaleItem.Quantity;
                    }
                    else
                    {
                        _context.SaleItems.Add(exchangeItem);
                    }
                }

                // Update sale metadata
                if (saleDto.Notes != null) sale.Notes = saleDto.Notes;
                sale.PaymentMethod = saleDto.PaymentMethod;
                sale.DiscountType = saleDto.DiscountType;
                sale.DiscountValue = saleDto.DiscountValue;

                // Recalculate totals from fresh data
                var updatedSaleItems = await _context.SaleItems
                    .Where(si => si.SaleId == sale.Id)
                    .Include(si => si.Item)
                    .ToListAsync();

                decimal totalAmount = updatedSaleItems.Sum(si => si.TotalPrice);
                decimal totalCost = updatedSaleItems.Sum(si => si.Item.CostPrice * si.Quantity);

                decimal discountAmount = 0;
                if (saleDto.DiscountType == DiscountType.Percentage)
                {
                    discountAmount = totalAmount * (saleDto.DiscountValue / 100m);
                }
                else if (saleDto.DiscountType == DiscountType.FixedAmount)
                {
                    if (saleDto.DiscountValue > totalAmount)
                        throw new InvalidOperationException($"Discount amount ({saleDto.DiscountValue}) cannot exceed total amount ({totalAmount})");
                    discountAmount = saleDto.DiscountValue;
                }

                sale.TotalAmount = totalAmount;
                sale.DiscountAmount = discountAmount;
                sale.DiscountedTotalPrice = totalAmount - discountAmount;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            return await GetSaleById(sale.Id, userPrincipal);
        }
        public static class NumberToWordsConverter
        {
            private static readonly string[] Units = { "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", 
                "Eleven", "Twelve", "Thirteen", "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen" };
            private static readonly string[] Tens = { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };

            public static string ConvertToWords(decimal number)
            {
                if (number == 0)
                    return "Zero only";

                long dollars = (long)Math.Floor(number);
                int cents = (int)((number - dollars) * 100);

                string result = ConvertToWords(dollars) + " Rupees";

                if (cents > 0)
                {
                    result += " and " + ConvertToWords(cents) + " Paisa";
                }

                return result + " only";
            }

            private static string ConvertToWords(long number)
            {
                if (number < 20)
                    return Units[number];
        
                if (number < 100)
                    return Tens[number / 10] + ((number % 10 > 0) ? " " + ConvertToWords(number % 10) : "");
        
                if (number < 1000)
                    return Units[number / 100] + " Hundred" + ((number % 100 > 0) ? " and " + ConvertToWords(number % 100) : "");
        
                if (number < 100000)
                    return ConvertToWords(number / 1000) + " Thousand" + ((number % 1000 > 0) ? " " + ConvertToWords(number % 1000) : "");
        
                if (number < 10000000)
                    return ConvertToWords(number / 100000) + " Lakh" + ((number % 100000 > 0) ? " " + ConvertToWords(number % 100000) : "");
        
                return ConvertToWords(number / 10000000) + " Crore" + ((number % 10000000 > 0) ? " " + ConvertToWords(number % 10000000) : "");
            }
        }
    }
}