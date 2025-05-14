namespace InventoryManagement.DTOs.Users
{
    public class UserDto
    {
        public string Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string UserName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
        public bool IsActive { get; set; }
        public ICollection<string> Roles { get; set; } = new List<string>();
        public ICollection<Guid> StoreIds { get; set; } = new List<Guid>();

        public ICollection<UserStoreDto> OwnedStores { get; set; } = new List<UserStoreDto>();
        public ICollection<UserStoreDto> CustomerStores { get; set; } = new List<UserStoreDto>();
    }

    public class UserStoreDto
    {
        public Guid StoreId { get; set; }
        public string StoreName { get; set; }
        public DateTime AssociationDate { get; set; }
    }

    public class UserCreateDto
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string Role { get; set; }
        public Guid? StoreId { get; set; }
    }

    public class UserUpdateDto
    {
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }
    }

    public class UserRoleDto
    {
        public string UserId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string CurrentRole { get; set; }
        public ICollection<RoleOptionDto> AvailableRoles { get; set; } = new List<RoleOptionDto>();
    }

    public class RoleOptionDto
    {
        public string RoleName { get; set; }
        public string Description { get; set; }
    }
}