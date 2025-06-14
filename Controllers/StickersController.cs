// StickersController.cs
using InventoryManagement.Services.Stickers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace InventoryManagement.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class StickersController : ControllerBase
    {
        private readonly IStickerService _stickerService;

        public StickersController(IStickerService stickerService)
        {
            _stickerService = stickerService;
        }

        [HttpPost("generate")]
        public async Task<IActionResult> GenerateStickers([FromQuery] Guid storeId, [FromBody] List<Guid> itemIds)
        {
            try
            {
                var pdfBytes = await _stickerService.GenerateStickersPdf(storeId, itemIds, User);
                return File(pdfBytes, "application/pdf", "item-stickers.pdf");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }
    }
}