//using AutoMapper;
//using InventoryManagement.Data;
//using InventoryManagement.DTOs.Users;
//using InventoryManagement.Models;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.EntityFrameworkCore;
//using System.Security.Claims;
//using System.Linq;
//using System.Threading.Tasks;
//using InventoryManagement.Services.Stores;

//namespace InventoryManagement.Services.Users
//{
//    public class UserService : IUserService
//    {
//        private readonly ApplicationDbContext _context;
//        private readonly UserManager<User> _userManager;
//        private readonly RoleManager<IdentityRole> _roleManager;
//        private readonly IMapper _mapper;
//        private readonly IStoreService _storeService;

//        public UserService(
//            ApplicationDbContext context,
//            UserManager<User> userManager,
//            RoleManager<IdentityRole> roleManager,
//            IMapper mapper,
//            IStoreService storeService)
//        {
//            _context = context;
//            _userManager = userManager;
//            _roleManager = roleManager;
//            _mapper = mapper;
//            _storeService = storeService;
//        }

//        public async Task<IEnumerable<UserDto>> GetAllUsers(ClaimsPrincipal userPrincipal)
//        {
//            var currentUser = await _userManager.GetUserAsync(userPrincipal);
//            if (currentUser == null) throw new UnauthorizedAccessException("User not found");

//            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");

//            IQueryable<User> usersQuery = _context.Users.Include(u => u.OwnedStores)
//                                                      .Include(u => u.CustomerStores)
//                                                      .ThenInclude(ss => ss.Store);

//            if (!isAdmin)
//            {
//                var storeIds = await _context.Stores
//                    .Where(s => s.OwnerId == currentUser.Id)
//                    .Select(s => s.Id)
//                    .ToListAsync();

//                usersQuery = usersQuery.Where(u =>
//                    u.CustomerSales.Any(s => storeIds.Contains(s.StoreId)) ||
//                    u.CustomerStores.Any(ss => storeIds.Contains(ss.StoreId)));
//            }

//            var users = await usersQuery.ToListAsync();
//            var userDtos = new List<UserDto>();

//            foreach (var user in users)
//            {
//                var userDto = _mapper.Map<UserDto>(user);
//                userDto.Roles = (await _userManager.GetRolesAsync(user)).ToList();
//                userDtos.Add(userDto);
//            }

//            return userDtos;
//        }

//        public async Task<UserDto> GetUserById(string id, ClaimsPrincipal userPrincipal)
//        {
//            var currentUser = await _userManager.GetUserAsync(userPrincipal);
//            if (currentUser == null)
//            {
//                throw new UnauthorizedAccessException("User not found");
//            }

//            var user = await _userManager.FindByIdAsync(id);
//            if (user == null)
//            {
//                throw new KeyNotFoundException("User not found");
//            }

//            // Check permissions
//            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
//            if (!isAdmin)
//            {
//                // Check if the user is associated with any of the owner's stores
//                var isAssociated = await _context.Stores
//                    .AnyAsync(s => s.OwnerId == currentUser.Id &&
//                                 (s.Sales.Any(sa => sa.CustomerId == user.Id) ||
//                                  s.Staff.Any(st => st.UserId == user.Id)));

//                if (!isAssociated)
//                {
//                    throw new UnauthorizedAccessException("You don't have permission to access this user");
//                }
//            }

//            var userDto = _mapper.Map<UserDto>(user);
//            userDto.Roles = (await _userManager.GetRolesAsync(user)).ToList();
//            userDto.StoreIds = await _context.Stores
//                .Where(s => s.Staff.Any(st => st.UserId == user.Id) ||
//                           s.Sales.Any(sa => sa.CustomerId == user.Id))
//                .Select(s => s.Id)
//                .ToListAsync();

//            return userDto;
//        }

//        public async Task<UserDto> CreateUser(UserCreateDto userDto, ClaimsPrincipal userPrincipal)
//        {
//            var currentUser = await _userManager.GetUserAsync(userPrincipal);
//            if (currentUser == null)
//            {
//                throw new UnauthorizedAccessException("User not found");
//            }

//            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
//            var isOwner = await _userManager.IsInRoleAsync(currentUser, "Owner");

//            // Validate role assignment
//            if (!isAdmin)
//            {
//                if (userDto.Role == "Admin")
//                {
//                    throw new UnauthorizedAccessException("Only admins can create admin users");
//                }

//                if (userDto.Role == "Owner" && !isOwner)
//                {
//                    throw new UnauthorizedAccessException("Only owners can create other owner users");
//                }

//                // Owners can only assign users to their stores
//                if (userDto.StoreId.HasValue)
//                {
//                    await _storeService.GetStoreById(userDto.StoreId.Value, userPrincipal);
//                }
//            }

//            // Create user
//            var user = new User
//            {
//                UserName = userDto.Email,
//                Email = userDto.Email,
//                FirstName = userDto.FirstName,
//                LastName = userDto.LastName
//            };

//            var result = await _userManager.CreateAsync(user, userDto.Password);
//            if (!result.Succeeded)
//            {
//                throw new ApplicationException(string.Join(", ", result.Errors.Select(e => e.Description)));
//            }

//            // Assign role
//            if (!string.IsNullOrEmpty(userDto.Role))
//            {
//                if (!await _roleManager.RoleExistsAsync(userDto.Role))
//                {
//                    throw new KeyNotFoundException($"Role '{userDto.Role}' does not exist");
//                }

//                await _userManager.AddToRoleAsync(user, userDto.Role);
//            }

//            // Add to store if specified
//            if (userDto.StoreId.HasValue)
//            {
//                await AddUserToStore(user.Id, userDto.StoreId.Value, userPrincipal);
//            }

//            return await GetUserById(user.Id, userPrincipal);
//        }

//        public async Task<UserDto> UpdateUser(string id, UserUpdateDto userDto, ClaimsPrincipal userPrincipal)
//        {
//            var currentUser = await _userManager.GetUserAsync(userPrincipal);
//            if (currentUser == null)
//            {
//                throw new UnauthorizedAccessException("User not found");
//            }

//            var user = await _userManager.FindByIdAsync(id);
//            if (user == null)
//            {
//                throw new KeyNotFoundException("User not found");
//            }

//            // Check permissions
//            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
//            if (!isAdmin)
//            {
//                // Check if the user is associated with any of the owner's stores
//                var isAssociated = await _context.Stores
//                    .AnyAsync(s => s.OwnerId == currentUser.Id &&
//                                 (s.Sales.Any(sa => sa.CustomerId == user.Id) ||
//                                  s.Staff.Any(st => st.UserId == user.Id)));

//                if (!isAssociated)
//                {
//                    throw new UnauthorizedAccessException("You don't have permission to update this user");
//                }
//            }

//            // Update user properties
//            user.FirstName = userDto.FirstName;
//            user.LastName = userDto.LastName;
//            user.Email = userDto.Email;
//            user.UserName = userDto.Email;

//            var result = await _userManager.UpdateAsync(user);
//            if (!result.Succeeded)
//            {
//                throw new ApplicationException(string.Join(", ", result.Errors.Select(e => e.Description)));
//            }

//            // Update password if provided
//            if (!string.IsNullOrEmpty(userDto.Password))
//            {
//                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
//                result = await _userManager.ResetPasswordAsync(user, token, userDto.Password);
//                if (!result.Succeeded)
//                {
//                    throw new ApplicationException(string.Join(", ", result.Errors.Select(e => e.Description)));
//                }
//            }

//            // Update role if provided and current user is admin
//            if (!string.IsNullOrEmpty(userDto.Role) && isAdmin)
//            {
//                var currentRoles = await _userManager.GetRolesAsync(user);
//                await _userManager.RemoveFromRolesAsync(user, currentRoles);
//                await _userManager.AddToRoleAsync(user, userDto.Role);
//            }

//            return await GetUserById(user.Id, userPrincipal);
//        }

//        public async Task DeleteUser(string id, ClaimsPrincipal userPrincipal)
//        {
//            var currentUser = await _userManager.GetUserAsync(userPrincipal);
//            if (currentUser == null)
//            {
//                throw new UnauthorizedAccessException("User not found");
//            }

//            var user = await _userManager.FindByIdAsync(id);
//            if (user == null)
//            {
//                throw new KeyNotFoundException("User not found");
//            }

//            // Check permissions
//            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
//            if (!isAdmin)
//            {
//                // Check if the user is associated with any of the owner's stores
//                var isAssociated = await _context.Stores
//                    .AnyAsync(s => s.OwnerId == currentUser.Id &&
//                                 (s.Sales.Any(sa => sa.CustomerId == user.Id) ||
//                                  s.Staff.Any(st => st.UserId == user.Id)));

//                if (!isAssociated)
//                {
//                    throw new UnauthorizedAccessException("You don't have permission to delete this user");
//                }
//            }

//            var result = await _userManager.DeleteAsync(user);
//            if (!result.Succeeded)
//            {
//                throw new ApplicationException(string.Join(", ", result.Errors.Select(e => e.Description)));
//            }
//        }

//        public async Task<IEnumerable<UserDto>> GetStoreUsers(Guid storeId, ClaimsPrincipal userPrincipal)
//        {
//            // Verify the user owns the store
//            await _storeService.GetStoreById(storeId, userPrincipal);

//            var users = await _context.Users
//                .Where(u => u.CustomerSales.Any(s => s.StoreId == storeId) ||
//                           u.CustomerStores.Any(ss => ss.StoreId == storeId))
//                .ToListAsync();

//            var userDtos = new List<UserDto>();
//            foreach (var user in users)
//            {
//                var userDto = _mapper.Map<UserDto>(user);
//                userDto.Roles = (await _userManager.GetRolesAsync(user)).ToList();
//                userDto.StoreIds = new List<Guid> { storeId };
//                userDtos.Add(userDto);
//            }

//            return userDtos;
//        }

//        public async Task AddUserToStore(string userId, Guid storeId, ClaimsPrincipal userPrincipal)
//        {
//            // Verify the user owns the store
//            await _storeService.GetStoreById(storeId, userPrincipal);

//            var user = await _userManager.FindByIdAsync(userId);
//            if (user == null)
//            {
//                throw new KeyNotFoundException("User not found");
//            }

//            // Check if already associated
//            var exists = await _context.StoreCustomers
//                .AnyAsync(ss => ss.UserId == userId && ss.StoreId == storeId);

//            if (!exists)
//            {
//                _context.StoreCustomers.Add(new StoreCustomer
//                {
//                    UserId = userId,
//                    StoreId = storeId
//                });
//                await _context.SaveChangesAsync();
//            }
//        }

//        public async Task RemoveUserFromStore(string userId, Guid storeId, ClaimsPrincipal userPrincipal)
//        {
//            // Verify the user owns the store
//            await _storeService.GetStoreById(storeId, userPrincipal);

//            var staff = await _context.StoreCustomers
//                .FirstOrDefaultAsync(ss => ss.UserId == userId && ss.StoreId == storeId);

//            if (staff != null)
//            {
//                _context.StoreCustomers.Remove(staff);
//                await _context.SaveChangesAsync();
//            }
//        }

       
//    }
//}