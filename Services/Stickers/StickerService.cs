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
            await _storeService.GetStoreById(storeId, user);

            // Get all items with their attributes ordered by ID for consistency
            var items = await _context.Items
                .Where(i => itemIds.Contains(i.Id))
                .Include(i => i.Attributes)
                .OrderBy(i => i.Id)
                .ToListAsync();

            // Create one continuous list of all stickers from all items
            var allStickers = new List<StickerDto>();
            foreach (var item in items)
            {
                var size = item.Attributes.FirstOrDefault(a => a.AttributeName == "size")?.AttributeValue ?? "";

                for (int i = 0; i < item.Quantity; i++)
                {
                    allStickers.Add(new StickerDto
                    {
                        Barcode = GetBarcodeFromId(item.Id),
                        ItemName = item.Name,
                        Size = size,
                        Price = $"Rs. {item.Price:0.##}",
                        StorageLocation = item.StorageLocation.ToString()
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
            page.Margin(10, Unit.Millimetre);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(8));
        }

        private void RenderStickerGrid(IContainer container, List<StickerDto> stickers)
        {
            container.Grid(grid =>
            {
                grid.VerticalSpacing(1, Unit.Millimetre);
                grid.HorizontalSpacing(1, Unit.Millimetre);
                grid.Columns(5); // 5 columns

                foreach (var sticker in stickers)
                {
                    grid.Item().Height(21.2f, Unit.Millimetre).Border(1).Padding(2).Column(column =>
                    {
                        column.Spacing(1);

                        // Barcode and Location row
                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Height(15).AlignCenter().AlignMiddle().Element(e => BarcodeImage(e, sticker.Barcode));
                            row.RelativeItem().AlignRight().AlignMiddle().Text($"Loc: {sticker.StorageLocation}");
                        });

                        // Item name (can take up to 2 lines)
                        column.Item().Text(text =>
                        {
                            text.AlignCenter();
                            text.Span(sticker.ItemName).FontSize(7).LineHeight(0.9f);
                        });

                        // Size and Price in same line
                        column.Item().Row(row =>
                        {
                            row.RelativeItem().AlignLeft().Text(sticker.Size);
                            row.RelativeItem().AlignRight().Text(sticker.Price);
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
                    Height = 15,
                    Width = 80,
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