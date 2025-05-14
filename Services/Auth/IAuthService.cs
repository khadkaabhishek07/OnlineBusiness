// Services/Auth/IAuthService.cs
using InventoryManagement.DTOs.Auth;

namespace InventoryManagement.Services.Auth
{
    public interface IAuthService
    {
        Task<AuthResponseDto> Register(RegisterDto registerDto);
        Task<AuthResponseDto> Login(LoginDto loginDto);
        Task<AuthResponseDto> RefreshToken(RefreshTokenDto refreshTokenDto);
    }
}