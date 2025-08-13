// Create a new file Services/CustomerService.cs
using System;
using System.Threading.Tasks;
using InventoryManagement.Data;
using InventoryManagement.DTOs.Customers;
using InventoryManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Services.Customers
{
    public class CustomerService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public CustomerService(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<User> CreateCustomerForStoreAsync(CreateCustomerDTO customerDto, Guid storeId, string storeOwnerId)
        {
            // Store verification 
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.Id == storeId && s.OwnerId == storeOwnerId);
            if (store == null)
            {
                throw new InvalidOperationException("Store not found or you're not the owner");
            }

            // Only check for existing user if email is provided
            User? existingUser = null;
            if (!string.IsNullOrEmpty(customerDto.Email))
            {
                existingUser = await _userManager.FindByEmailAsync(customerDto.Email);
                if (existingUser != null)
                {
                    // Existing customer check logic
                    var existingCustomer = await _context.StoreCustomers
                        .FirstOrDefaultAsync(sc => sc.StoreId == storeId && sc.CustomerId == existingUser.Id);

                    if (existingCustomer != null)
                    {
                        throw new InvalidOperationException("This customer is already associated with your store");
                    }

                    // Add existing user as customer
                    var storeCustomer = new StoreCustomer { StoreId = storeId, CustomerId = existingUser.Id };
                    _context.StoreCustomers.Add(storeCustomer);
                    await _context.SaveChangesAsync();
                    return existingUser;
                }
            }

            // Generate username based on email or fallback to phone number
            var username = !string.IsNullOrEmpty(customerDto.Email) 
                ? customerDto.Email 
                : GenerateUsernameFromPhone(customerDto.PhoneNumber);

            // Create new user
            var user = new User
            {
                UserName = username,
                Email = customerDto.Email,
                FirstName = customerDto.FirstName,
                LastName = customerDto.LastName,
                PhoneNumber = customerDto.PhoneNumber,
                Address = customerDto.Address,
                DateOfBirth = customerDto.DateOfBirth
            };

            var result = await _userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            // Add to customer role
            await _userManager.AddToRoleAsync(user, "Customer");

            // Add to store customers
            _context.StoreCustomers.Add(new StoreCustomer { StoreId = storeId, CustomerId = user.Id });
            await _context.SaveChangesAsync();

            return user;
        }

        private string GenerateUsernameFromPhone(string phoneNumber)
        {
            // Clean phone number and make it username-friendly
            var cleanPhone = new string(phoneNumber.Where(char.IsDigit).ToArray());
            return $"user_{cleanPhone}";
        }

        public async Task<List<User>> GetCustomersForStoreAsync(Guid storeId, string storeOwnerId)
        {
            // Verify the store exists and the user is the owner
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.Id == storeId && s.OwnerId == storeOwnerId);
            if (store == null)
            {
                throw new InvalidOperationException("Store not found or you're not the owner");
            }

            var customers = await _context.StoreCustomers
                .Where(sc => sc.StoreId == storeId)
                .Include(sc => sc.Customer)
                .Select(sc => sc.Customer)
                .Where(c => c.IsActive)
                .ToListAsync();

            return customers;
        }

        public async Task<bool> IsCustomerInStoreAsync(string customerId, Guid storeId)
        {
            return await _context.StoreCustomers
                .AnyAsync(sc => sc.CustomerId == customerId && sc.StoreId == storeId);
        }

        public async Task<List<User>> GetCustomersWithUpcomingBirthdaysAsync(Guid storeId, string storeOwnerId, int daysInAdvance = 30)
        {
            // Verify the store exists and the user is the owner
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.Id == storeId && s.OwnerId == storeOwnerId);
            if (store == null)
            {
                throw new InvalidOperationException("Store not found or you're not the owner");
            }

            var today = DateTime.Today;
            var targetDate = today.AddDays(daysInAdvance);

            // For dates that wrap around to next year
            var nextYear = today.Year + 1;

            var customers = await _context.StoreCustomers
                .Where(sc => sc.StoreId == storeId)
                .Include(sc => sc.Customer)
                .Select(sc => sc.Customer)
                .Where(c => c.DateOfBirth.HasValue)
                .ToListAsync();

            // Filter and sort in memory due to EF Core limitations with date operations
            return customers
                .Where(c =>
                {
                    var dob = c.DateOfBirth.Value;
                    var thisYearDob = new DateTime(today.Year, dob.Month, dob.Day);
                    var nextYearDob = new DateTime(nextYear, dob.Month, dob.Day);

                    return (thisYearDob >= today && thisYearDob <= targetDate) ||
                           (nextYearDob <= targetDate && dob.Month == 1); // Handle January birthdays
                })
                .OrderBy(c =>
                {
                    var dob = c.DateOfBirth.Value;
                    var thisYearDob = new DateTime(today.Year, dob.Month, dob.Day);
                    return thisYearDob < today
                        ? new DateTime(nextYear, dob.Month, dob.Day) // Next year's date
                        : thisYearDob;
                })
                .ToList();
        }
        
        public async Task<User> UpdateCustomerAsync(string customerId, Guid storeId, string storeOwnerId, UpdateCustomerDTO customerDto)
        {
            // Verify the store exists and the user is the owner
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.Id == storeId && s.OwnerId == storeOwnerId);
            if (store == null)
            {
                throw new InvalidOperationException("Store not found or you're not the owner");
            }

            // Verify the customer exists and belongs to this store
            var storeCustomer = await _context.StoreCustomers
                .Include(sc => sc.Customer)
                .FirstOrDefaultAsync(sc => sc.StoreId == storeId && sc.CustomerId == customerId);
            
            if (storeCustomer == null)
            {
                throw new KeyNotFoundException("Customer not found in this store");
            }

            var customer = storeCustomer.Customer;

            // Update properties
            customer.FirstName = customerDto.FirstName;
            customer.LastName = customerDto.LastName;
            customer.PhoneNumber = customerDto.PhoneNumber;
            customer.Address = customerDto.Address;
            customer.DateOfBirth = customerDto.DateOfBirth;

            await _userManager.UpdateAsync(customer);
            return customer;
        }

        public async Task<bool> DisableCustomerAsync(string customerId, Guid storeId, string storeOwnerId)
        {
            var store = await _context.Stores.FirstOrDefaultAsync(s => s.Id == storeId && s.OwnerId == storeOwnerId);
            if (store == null) throw new InvalidOperationException("Store not found or you're not the owner");

            var storeCustomer = await _context.StoreCustomers
                                    .Include(sc => sc.Customer)
                                    .FirstOrDefaultAsync(sc => sc.StoreId == storeId && sc.CustomerId == customerId)
                                ?? throw new KeyNotFoundException("Customer not found in this store");

            var customer = storeCustomer.Customer;
            customer.IsActive = false;
    
            if (!string.IsNullOrEmpty(customer.Email))
            {
                customer.Email = null;
                customer.NormalizedEmail = null;
                customer.UserName = $"user_{DateTime.UtcNow:yyyyMMddHHmmss}_{customer.Id.Replace("-", "")}";
                customer.NormalizedUserName = customer.UserName.ToUpperInvariant();
            }

            // Direct update without transaction
            _context.Users.Update(customer);
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex)
            {
                throw new InvalidOperationException("Failed to update customer", ex);
            }
        }
    }
}