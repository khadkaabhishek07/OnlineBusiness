//using InventoryManagement.DTOs.Users;
//using System.Security.Claims;
//using System.Collections.Generic;
//using System.Threading.Tasks;

//namespace InventoryManagement.Services.Users
//{
//    public interface IUserService
//    {
//        Task<IEnumerable<UserDto>> GetAllUsers(ClaimsPrincipal userPrincipal);
//        Task<UserDto> GetUserById(string id, ClaimsPrincipal userPrincipal);
//        Task<UserDto> CreateUser(UserCreateDto userDto, ClaimsPrincipal userPrincipal);
//        Task<UserDto> UpdateUser(string id, UserUpdateDto userDto, ClaimsPrincipal userPrincipal);
//        Task DeleteUser(string id, ClaimsPrincipal userPrincipal);
//        Task<IEnumerable<UserDto>> GetStoreUsers(Guid storeId, ClaimsPrincipal userPrincipal);
//        Task AddUserToStore(string userId, Guid storeId, ClaimsPrincipal userPrincipal);
//        Task RemoveUserFromStore(string userId, Guid storeId, ClaimsPrincipal userPrincipal);
//    }
//}