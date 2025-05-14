//using InventoryManagement.DTOs.Users;
//using InventoryManagement.Services.Users;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using System.Threading.Tasks;
//using System.Collections.Generic;

//namespace InventoryManagement.Controllers
//{
//    [Authorize]
//    [Route("api/[controller]")]
//    [ApiController]
//    public class UsersController : ControllerBase
//    {
//        private readonly IUserService _userService;

//        public UsersController(IUserService userService)
//        {
//            _userService = userService;
//        }

//        [HttpGet]
//        public async Task<ActionResult<IEnumerable<UserDto>>> GetAllUsers()
//        {
//            var users = await _userService.GetAllUsers(User);
//            return Ok(users);
//        }

//        [HttpGet("{id}")]
//        public async Task<ActionResult<UserDto>> GetUser(string id)
//        {
//            var user = await _userService.GetUserById(id, User);
//            return Ok(user);
//        }

//        [HttpPost]
//        public async Task<ActionResult<UserDto>> CreateUser([FromBody] UserCreateDto userDto)
//        {
//            var user = await _userService.CreateUser(userDto, User);
//            return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user);
//        }

//        [HttpPut("{id}")]
//        public async Task<ActionResult<UserDto>> UpdateUser(string id, [FromBody] UserUpdateDto userDto)
//        {
//            var user = await _userService.UpdateUser(id, userDto, User);
//            return Ok(user);
//        }

//        [HttpDelete("{id}")]
//        public async Task<IActionResult> DeleteUser(string id)
//        {
//            await _userService.DeleteUser(id, User);
//            return NoContent();
//        }

//        [HttpGet("store/{storeId}")]
//        public async Task<ActionResult<IEnumerable<UserDto>>> GetStoreUsers(Guid storeId)
//        {
//            var users = await _userService.GetStoreUsers(storeId, User);
//            return Ok(users);
//        }

//        [HttpPost("{userId}/store/{storeId}")]
//        public async Task<IActionResult> AddUserToStore(string userId, Guid storeId)
//        {
//            await _userService.AddUserToStore(userId, storeId, User);
//            return NoContent();
//        }

//        [HttpDelete("{userId}/store/{storeId}")]
//        public async Task<IActionResult> RemoveUserFromStore(string userId, Guid storeId)
//        {
//            await _userService.RemoveUserFromStore(userId, storeId, User);
//            return NoContent();
//        }
//    }
//}