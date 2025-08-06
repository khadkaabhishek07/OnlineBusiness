using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.DTOs.Customers
{
    public class CreateCustomerDTO
    {
        [Required]
        public string FirstName { get; set; }

        [Required]
        public string LastName { get; set; }

        [EmailAddress(ErrorMessage = "If provided, email must be valid")]
        public string? Email { get; set; } = null;

        [Required]
        [Phone]
        public string PhoneNumber { get; set; }

        public string Address { get; set; }

        public DateTime? DateOfBirth { get; set; }
    }
    
    public class UpdateCustomerDTO
    {
        [Required]
        public string FirstName { get; set; }

        [Required]
        public string LastName { get; set; }

        [Required]
        [Phone]
        public string PhoneNumber { get; set; }

        public string Address { get; set; }

        public DateTime? DateOfBirth { get; set; }
    }
}
