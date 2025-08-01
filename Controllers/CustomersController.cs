// Create a new file Controllers/CustomersController.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using InventoryManagement.DTOs.Customers;
using InventoryManagement.Models;
using InventoryManagement.Services.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly CustomerService _customerService;
        private readonly UserManager<User> _userManager;

        public CustomersController(CustomerService customerService, UserManager<User> userManager)
        {
            _customerService = customerService;
            _userManager = userManager;
        }

        [HttpPost("{storeId}")]
        public async Task<IActionResult> CreateCustomer(Guid storeId, [FromBody] CreateCustomerDTO customerDto)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            try
            {
                var customer = await _customerService.CreateCustomerForStoreAsync(customerDto, storeId, currentUser.Id);
                return Ok(customer);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("{storeId}")]
        public async Task<IActionResult> GetCustomers(Guid storeId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            try
            {
                var customers = await _customerService.GetCustomersForStoreAsync(storeId, currentUser.Id);
                return Ok(customers);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("{storeId}/upcoming-birthdays")]
        public async Task<IActionResult> GetCustomersWithUpcomingBirthdays(Guid storeId, [FromQuery] int daysInAdvance = 30)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            try
            {
                var customers = await _customerService.GetCustomersWithUpcomingBirthdaysAsync(storeId, currentUser.Id, daysInAdvance);
                return Ok(customers);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }
        
        // Add these endpoints to the CustomersController

        [HttpPut("{storeId}/{customerId}")]
        public async Task<IActionResult> UpdateCustomer(Guid storeId, string customerId, [FromBody] UpdateCustomerDTO customerDto)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            try
            {
                var customer = await _customerService.UpdateCustomerAsync(customerId, storeId, currentUser.Id, customerDto);
                return Ok(customer);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpPatch("{storeId}/{customerId}/disable")]
        public async Task<IActionResult> DisableCustomer(Guid storeId, string customerId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            try
            {
                var result = await _customerService.DisableCustomerAsync(customerId, storeId, currentUser.Id);
                return result ? Ok() : BadRequest("Failed to disable customer");
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }
    }
}