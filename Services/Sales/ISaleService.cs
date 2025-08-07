using InventoryManagement.DTOs.Sales;
using System.Security.Claims;

namespace InventoryManagement.Services.Sales
{
    public interface ISaleService
    {
        Task<SaleResponseDto> CreateSale(SaleCreateDto saleDto, ClaimsPrincipal user);
        Task<IEnumerable<SaleResponseDto>> GetSalesByStore(Guid storeId, ClaimsPrincipal user, DateTime? date = null);
        Task<SaleResponseDto> GetSaleById(Guid id, ClaimsPrincipal user);
        Task DeleteSale(Guid id, ClaimsPrincipal user);
        Task<CustomerTransactionHistoryDto> GetCustomerTransactionHistory(string customerId, Guid storeId, ClaimsPrincipal user);
        Task<byte[]> GenerateBillPdf(Guid saleId, ClaimsPrincipal userPrincipal);
        Task<byte[]> GenerateSalesReportPdf(DateTime fromDate, DateTime toDate, Guid storeId, ClaimsPrincipal userPrincipal);
        Task<SaleResponseDto> UpdateSale(Guid saleId, SaleUpdateDto saleDto, ClaimsPrincipal user);
    }
}