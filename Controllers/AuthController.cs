using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeMealApp.Data;
using OfficeMealApp.Models;

namespace OfficeMealApp.Controllers
{
    public class AuthController : Controller
    {
        private readonly OfficeMealDbContext _db;

        public AuthController(OfficeMealDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToDashboard();
            }

            ViewBag.ReturnUrl = returnUrl;
            ViewBag.DemoUsers = _db.Users.OrderBy(u => u.Id).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string emailOrEmpId, string password, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(emailOrEmpId) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError(string.Empty, "Please enter Email/Employee ID and Password.");
                ViewBag.DemoUsers = await _db.Users.OrderBy(u => u.Id).ToListAsync();
                return View();
            }

            string inputHash = DbInitializer.HashPassword(password);

            var user = await _db.Users.FirstOrDefaultAsync(u => 
                (u.Email.ToLower() == emailOrEmpId.ToLower() || u.EmployeeId.ToLower() == emailOrEmpId.ToLower())
                && u.PasswordHash == inputHash);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid credentials. (Demo password is: Password123!)");
                ViewBag.DemoUsers = await _db.Users.OrderBy(u => u.Id).ToListAsync();
                return View();
            }

            await SignInUserAsync(user);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToDashboard();
        }

        [HttpPost]
        public async Task<IActionResult> QuickLogin(int userId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user == null)
            {
                return RedirectToAction(nameof(Login));
            }

            await SignInUserAsync(user);
            return RedirectToDashboard();
        }

        [HttpPost]
        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        private async Task SignInUserAsync(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("EmployeeId", user.EmployeeId),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("IsMealEatingMember", user.IsMealEatingMember.ToString()),
                new Claim("IsAssistantManager", user.IsAssistantManager.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }

        private IActionResult RedirectToDashboard()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }
            if (User.IsInRole("Manager") || User.HasClaim("IsAssistantManager", "True"))
            {
                return RedirectToAction("Index", "Manager");
            }
            return RedirectToAction("Index", "Member");
        }
    }
}
