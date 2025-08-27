using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfectPattern.Data;
using PerfectPattern.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace PerfectPattern.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Register: GET
        public IActionResult Register()
        {
            return View();
        }

        // Register: POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                if (_context.Users.Any(u => u.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "Email already exists.");
                    return View(model);
                }

                var user = new User
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    PasswordHash = HashPassword(model.Password),
                    PhoneNumber = model.PhoneNumber,
                    Country = model.Country ?? "UK",
                    Photo = "/images/defaultuser.png"

                };

                

                _context.Users.Add(user);
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Database error: {ex.Message}");
                    return View(model);
                }

                await SignInUser(user);
                return RedirectToAction("Index", "Home");
            }

            // Log validation errors for debugging
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                Console.WriteLine($"Validation Error: {error.ErrorMessage}");
            }
            return View(model);
        }
        // Login: GET
        public IActionResult Login()
        {
            return View();
        }

        // Login: POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ModelState.AddModelError("", "Email and password are required.");
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null || !VerifyPassword(password, user.PasswordHash))
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View();
            }

            await SignInUser(user);
            return RedirectToAction("Index", "Home");
        }

        // Update Profile: GET
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Login");
            }

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null) return NotFound();
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(User model)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    Console.WriteLine($"Validation Error: {error.ErrorMessage}");
                }
                return View(model);
            }

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null) return NotFound();

            // Update only changed fields
            if (model.FirstName != user.FirstName)
            {
                user.FirstName = model.FirstName;
            }

            if (model.LastName != user.LastName)
            {
                user.LastName = model.LastName;
            }

            if (model.PhoneNumber != user.PhoneNumber)
            {
                user.PhoneNumber = model.PhoneNumber;
            }

            if (model.Country != user.Country)
            {
                user.Country = model.Country ?? "UK"; // Ensure default if null
            }

            

            // PasswordHash is not updated unless explicitly provided (not in this form)

            try
            {
                await _context.SaveChangesAsync();
                await UpdateSession(user);
            }
            catch (DbUpdateException ex)
            {
                ModelState.AddModelError("", "Error updating profile: " + ex.InnerException?.Message);
                return View(model);
            }

            return RedirectToAction("Profile");
        }



        // Forgot Password: GET
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // Forgot Password: POST (Send OTP)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                ModelState.AddModelError("", "Email not found.");
                return View();
            }

            var otp = GenerateOTP();
            // In production, send OTP via email (not implemented here)
            HttpContext.Session.SetString("OTP", otp);
            HttpContext.Session.SetInt32("UserIdForReset", user.UserId);
            return RedirectToAction("VerifyOTP");
        }

        // Verify OTP: GET
        public IActionResult VerifyOTP()
        {
            return View();
        }

        // Verify OTP: POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyOTP(string otp)
        {
            var storedOTP = HttpContext.Session.GetString("OTP");
            if (otp != storedOTP)
            {
                ModelState.AddModelError("", "Invalid OTP.");
                return View();
            }
            return RedirectToAction("ResetPassword");
        }

        // Reset Password: GET
        public IActionResult ResetPassword()
        {
            return View();
        }

        // Reset Password: POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string newPassword)
        {
            var userId = HttpContext.Session.GetInt32("UserIdForReset");
            if (!userId.HasValue)
            {
                return RedirectToAction("ForgotPassword");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId.Value);
            if (user == null) return NotFound();

            user.PasswordHash = HashPassword(newPassword);
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("OTP");
            HttpContext.Session.Remove("UserIdForReset");
            return RedirectToAction("Login");
        }

        // Add/Update Address: GET
        public IActionResult Address()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var address = _context.Addresses.FirstOrDefault(a => a.UserId == int.Parse(userId));
            return View(address ?? new Address());
        }

        // Add/Update Address: POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Address(Address model)
        {
            if (ModelState.IsValid)
            {
                var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
                var existingAddress = await _context.Addresses.FirstOrDefaultAsync(a => a.UserId == userId);

                if (existingAddress != null)
                {
                    existingAddress.Street = model.Street;
                    existingAddress.City = model.City;
                    existingAddress.PostalCode = model.PostalCode;
                    existingAddress.Country = model.Country;
                }
                else
                {
                    model.UserId = userId;
                    _context.Addresses.Add(model);
                }

                //await _context.SaveChangesAsync();
                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Database error: {ex.Message}");
                    return View(model);
                }
                await UpdateSession(await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId));
                return RedirectToAction("Profile");
            }
            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                Console.WriteLine($"Validation Error: {error.ErrorMessage}");
            }
            return View(model);
        }

        // Delete Account
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var user = await _context.Users
                .Include(u => u.Carts)
                .Include(u => u.Wishlists)
                .Include(u => u.Orders)
                .Include(u => u.Designs)
                .Include(u => u.Comments)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null) return NotFound();

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        private async Task UpdateSession(User user)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await SignInUser(user);
        }

        private async Task SignInUser(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new Claim(ClaimTypes.Email, user.Email)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        }

        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }

        private bool VerifyPassword(string password, string storedHash)
        {
            var hash = HashPassword(password);
            return hash == storedHash;
        }

        private string GenerateOTP()
        {
            return new Random().Next(100000, 999999).ToString();
        }

        public class RegisterViewModel
        {
            [Required]
            [StringLength(50)]
            public string FirstName { get; set; }

            [Required]
            [StringLength(50)]
            public string LastName { get; set; }

            [Required]
            [EmailAddress]
            [StringLength(100)]
            public string Email { get; set; }

            [Required]
            [StringLength(100, MinimumLength = 6)]
            public string Password { get; set; }

            [StringLength(20)]
            public string PhoneNumber { get; set; }

            [StringLength(50)]
            public string Country { get; set; }

            
        }
    }
}
