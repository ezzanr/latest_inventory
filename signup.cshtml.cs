using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Inventory_Management.Data;
using Inventory_Management.Models;
using Microsoft.AspNetCore.Identity;
using System;

namespace Inventory_Management.Pages
{
    public class signupModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<Admin> _passwordHasher;

        public signupModel(ApplicationDbContext context)
        {
            _context = context;
            _passwordHasher = new PasswordHasher<Admin>();
        }

        [BindProperty]
        public InputModel Input { get; set; } = new InputModel();

        [TempData]
        public string? StatusMessage { get; set; }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Check if username already exists
            var existingAdmin = await _context.Admins
                .FirstOrDefaultAsync(a => a.Username.ToLower() == Input.Username.ToLower());

            if (existingAdmin != null)
            {
                ModelState.AddModelError("Input.Username", "Username already exists. Please choose another.");
                return Page();
            }

            // Create new admin account
            var newAdmin = new Admin
            {
                FirstName = Input.FirstName,
                LastName = Input.LastName,
                Username = Input.Username
                // PasswordHash set below
            };

            try
            {
                // Hash password before saving
                newAdmin.PasswordHash = _passwordHasher.HashPassword(newAdmin, Input.Password);

                _context.Admins.Add(newAdmin);
                await _context.SaveChangesAsync();

                StatusMessage = $"Account created successfully for {Input.FirstName} {Input.LastName}! Please sign in.";
                return RedirectToPage("/SignIn");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, "An error occurred while creating your account. Please try again.");
                Console.WriteLine($"Signup error: {ex.Message}");
                return Page();
            }
        }

        public class InputModel
        {
            [Required(ErrorMessage = "First name is required")]
            [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
            [Display(Name = "First Name")]
            public string FirstName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Last name is required")]
            [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
            [Display(Name = "Last Name")]
            public string LastName { get; set; } = string.Empty;

            [Required(ErrorMessage = "Username is required")]
            [StringLength(50, MinimumLength = 3, ErrorMessage = "Username must be between 3 and 50 characters")]
            [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Username can only contain letters, numbers, and underscores")]
            public string Username { get; set; } = string.Empty;

            [Required(ErrorMessage = "Password is required")]
            [DataType(DataType.Password)]
            [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long")]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "I agree to the Terms and Conditions")]
            [Range(typeof(bool), "true", "true", ErrorMessage = "You must accept the terms and conditions")]
            public bool AgreeTerms { get; set; }
        }
    }
}