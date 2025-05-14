using InventoryManagement.DTOs.Auth;
using InventoryManagement.Models;

namespace InventoryManagement.Services.Auth
{
    public interface ITokenService
    {
        Task<AuthResponseDto> GenerateTokens(User user);
        Task<AuthResponseDto> RefreshToken(string refreshToken);
    }
}