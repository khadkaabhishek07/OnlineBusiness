using InventoryManagement.Data;
using InventoryManagement.DTOs.Items;
using InventoryManagement.DTOs.Stickers;
using InventoryManagement.Services.Items;
using InventoryManagement.Services.Stores;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using ZXing;
using ZXing.Common;
using ZXing.ImageSharp;

namespace InventoryManagement.Services.Stickers
{
    public class StickerService : IStickerService
    {
        private readonly IItemService _itemService;
        private readonly IStoreService _storeService;
        private readonly ApplicationDbContext _context;

        public StickerService(
            IItemService itemService,
            IStoreService storeService,
            ApplicationDbContext context)
        {
            _itemService = itemService;
            _storeService = storeService;
            _context = context;
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public async Task<byte[]> GenerateStickersPdf(Guid storeId, List<Guid> itemIds, ClaimsPrincipal user)
        {
            // Verify the user owns the store
            var storeDto = await _storeService.GetStoreById(storeId, user);
            var storeName = storeDto.Name;

            // Get all items with their attributes ordered by ID for consistency
            var items = await _context.Items
                .Where(i => itemIds.Contains(i.Id))
                .Include(i => i.Attributes)
                .ToListAsync();
            
            // Preserve the exact order sent from the frontend
            items = items.OrderBy(i => itemIds.IndexOf(i.Id)).ToList();

            // Create one continuous list of all stickers from all items
            var allStickers = new List<StickerDto>();
            foreach (var item in items)
            {
                var size = item.Attributes
                    .FirstOrDefault(a => a.AttributeName.Trim().Equals("size", StringComparison.OrdinalIgnoreCase) 
                                         || a.AttributeName.Trim().Equals("sizes", StringComparison.OrdinalIgnoreCase))
                    ?.AttributeValue ?? "";
                
                var color = item.Attributes
                    .FirstOrDefault(a => a.AttributeName.Trim().Equals("color", StringComparison.OrdinalIgnoreCase) 
                                         || a.AttributeName.Trim().Equals("colors", StringComparison.OrdinalIgnoreCase)
                                        || a.AttributeName.Trim().Equals("colour", StringComparison.OrdinalIgnoreCase)
                                         || a.AttributeName.Trim().Equals("colours", StringComparison.OrdinalIgnoreCase))
                    ?.AttributeValue ?? "";

                
                for (int i = 0; i < item.Quantity; i++)
                {
                    allStickers.Add(new StickerDto
                    {
                        Barcode = GetBarcodeFromId(item.Id),
                        ItemName = item.Name,
                        Size = size,
                        Color = color,
                        Price = $"Rs. {item.Price:0.##}",
                        StorageLocation = item.StorageLocation.ToString(),
                        StoreName = storeName
                    });
                }
            }

            // Generate PDF with continuous sticker distribution
            var document = Document.Create(container =>
            {
                const int stickersPerPage = 65; // 5 columns × 13 rows
                int totalStickers = allStickers.Count;
                int totalPages = (int)Math.Ceiling((double)totalStickers / stickersPerPage);

                for (int pageIndex = 0; pageIndex < totalPages; pageIndex++)
                {
                    container.Page(page =>
                    {
                        ConfigurePage(page);

                        var pageStickers = allStickers
                            .Skip(pageIndex * stickersPerPage)
                            .Take(stickersPerPage)
                            .ToList();

                        RenderStickerGrid(page.Content(), pageStickers);
                    });
                }
            });

            // Generate PDF as byte array
            using var stream = new MemoryStream();
            document.GeneratePdf(stream);
            return stream.ToArray();
        }

        private void ConfigurePage(PageDescriptor page)
        {
            page.Size(PageSizes.A4);
            page.MarginTop(6, Unit.Millimetre);
            page.MarginLeft(-1, Unit.Millimetre);
            page.MarginBottom(0, Unit.Millimetre);
            page.MarginRight(2, Unit.Millimetre);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(8));
        }

        private void RenderStickerGrid(IContainer container, List<StickerDto> stickers)
        {
            container.Grid(grid =>
            {
                grid.VerticalSpacing(1.65f, Unit.Millimetre);
                grid.HorizontalSpacing(5.6f, Unit.Millimetre);
                grid.Columns(5);

                foreach (var sticker in stickers)
                {
                    grid.Item().Height(20.8f, Unit.Millimetre)
                        .Border(0) // Remove after testing
                        .PaddingTop(10)
                        .PaddingHorizontal(12f)
                        .Column(column =>
                        {
                            column.Spacing(0.5f);

                            // First row: Item Name (70%) and Location (30%)
                            column.Item().Row(row =>
                            {
                                row.RelativeItem(7).AlignLeft().Text(text =>
                                {
                                    var safeName = string.IsNullOrWhiteSpace(sticker.ItemName) ? "" : sticker.ItemName;
                                    var trimmedName = safeName.Length > 12 ? safeName.Substring(0, 12) : safeName;

                                    // Trim color
                                    var safeColor = string.IsNullOrWhiteSpace(sticker.Color) ? "" : sticker.Color.Trim();
                                    string trimmedColor = "";

                                    if (!string.IsNullOrWhiteSpace(safeColor))
                                    {
                                        var words = safeColor.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                                        if (words.Length == 1)
                                        {
                                            // Single word: take up to 5 chars
                                            trimmedColor = words[0].Length > 5 ? words[0].Substring(0, 5) : words[0];
                                        }
                                        else if (words.Length >= 2)
                                        {
                                            // Multiple words: 2 chars from each of first 2 words
                                            var firstPart = words[0].Length >= 2 ? words[0].Substring(0, 2) : words[0];
                                            var secondPart = words[1].Length >= 2 ? words[1].Substring(0, 2) : words[1];
                                            trimmedColor = $"{firstPart} {secondPart}";
                                        }
                                    }

                                    text.Span($"{trimmedName}({trimmedColor})")
                                        .Bold()
                                        .FontSize(6);
                                });

                                row.RelativeItem(3).AlignRight().Text(text =>
                                {
                                    text.Span($"Loc: {sticker.StorageLocation}")
                                        .FontSize(6);
                                });
                            });


                            // Barcode ID
                            column.Item().AlignCenter().Text(sticker.Barcode)
                                .FontSize(6)
                                .FontFamily(Fonts.Courier);

                            // Barcode Image
                            column.Item().AlignCenter().Height(15)
                                .Element(e => BarcodeImage(e, sticker.Barcode));

                            // Last row: Size and Price
                            column.Item().Row(row =>
                            {
                                row.RelativeItem().AlignLeft()
                                    .Text($"Size: {sticker.Size}")
                                    .FontSize(6);
                                row.RelativeItem().AlignRight()
                                    .Text(sticker.Price)
                                    .FontSize(6);
                            });

                            // Store Name (optional, still included)
                            column.Item().AlignCenter().Text(text =>
                            {
                                text.Span(sticker.StoreName)
                                    .FontSize(8);
                            });
                        });
                }
            });
        }

        private string GetBarcodeFromId(Guid id)
        {
            // Get last 12 characters of the GUID (24 hex characters)
            var hex = id.ToString("N").Substring(20);
            return hex.ToUpper();
        }

        private void BarcodeImage(IContainer container, string barcodeText)
        {
            var barcodeWriter = new ZXing.ImageSharp.BarcodeWriter<Rgba32>
            {
                Format = BarcodeFormat.CODE_128,
                Options = new EncodingOptions
                {
                    Height = 20,  // Increased vertical size
                    Width = 100,  // Increased horizontal size
                    Margin = 0,
                    PureBarcode = true
                }
            };

            // Generate barcode image
            var barcodeImage = barcodeWriter.Write(barcodeText);

            // Convert Image<Rgba32> to byte array
            using var memoryStream = new MemoryStream();
            barcodeImage.Save(memoryStream, new PngEncoder());
            var imageBytes = memoryStream.ToArray();

            // Add image to PDF
            container.Image(imageBytes, ImageScaling.FitArea);
        }
    }
}
