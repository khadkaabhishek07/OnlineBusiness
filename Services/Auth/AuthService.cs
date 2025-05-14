// Services/Auth/AuthService.cs
using Microsoft.AspNetCore.Identity;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Auth;
using InventoryManagement.Models;

namespace InventoryManagement.Services.Auth
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<User> _userManager;
        private readonly ITokenService _tokenService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuthService(
            UserManager<User> userManager,
            ITokenService tokenService,
            IHttpContextAccessor httpContextAccessor)
        {
            _userManager = userManager;
            _tokenService = tokenService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<AuthResponseDto> Register(RegisterDto registerDto)
        {
            // Get current user from context (the admin who is creating this user)
            var currentUser = await _userManager.GetUserAsync(_httpContextAccessor.HttpContext.User);
            if (currentUser == null || !await _userManager.IsInRoleAsync(currentUser, "Admin"))
            {
                throw new UnauthorizedAccessException("Only admins can register new users");
            }

            var user = new User
            {
                UserName = registerDto.Email,
                Email = registerDto.Email,
                FirstName = registerDto.FirstName,
                LastName = registerDto.LastName
            };

            var result = await _userManager.CreateAsync(user, registerDto.Password);

            if (!result.Succeeded)
            {
                throw new ApplicationException(string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            // Assign the role from the DTO (default to "User" if not specified)
            var role = string.IsNullOrEmpty(registerDto.Role) ? "User" : registerDto.Role;
            await _userManager.AddToRoleAsync(user, role);

            return await _tokenService.GenerateTokens(user);
        }

        public async Task<AuthResponseDto> Login(LoginDto loginDto)
        {
            var user = await _userManager.FindByEmailAsync(loginDto.Email);

            if (user == null || !await _userManager.CheckPasswordAsync(user, loginDto.Password))
            {
                throw new ApplicationException("Invalid email or password");
            }

            return await _tokenService.GenerateTokens(user);
        }

        public async Task<AuthResponseDto> RefreshToken(RefreshTokenDto refreshTokenDto)
        {
            return await _tokenService.RefreshToken(refreshTokenDto.RefreshToken);
        }
    }
}