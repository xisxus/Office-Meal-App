using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeMealApp.Data;
using OfficeMealApp.Models;
using OfficeMealApp.Services;

namespace OfficeMealApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly OfficeMealDbContext _db;
        private readonly MealCalculationService _calcService;

        public AdminController(OfficeMealDbContext db, MealCalculationService calcService)
        {
            _db = db;
            _calcService = calcService;
        }

        public async Task<IActionResult> Index()
        {
            var activeCycle = _calcService.GetActiveCycle();
            var allCycles = await _db.MealCycles.OrderByDescending(c => c.Id).ToListAsync();
            var users = await _db.Users.OrderBy(u => u.EmployeeId).ToListAsync();

            ViewBag.ActiveCycle = activeCycle;
            ViewBag.AllCycles = allCycles;
            ViewBag.Users = users;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCycleSettings(
            int cycleId, 
            string name, 
            DateTime startDate, 
            DateTime endDate, 
            TimeSpan cutoffTime, 
            decimal subsidyPercentage, 
            decimal khalaBill)
        {
            var cycle = await _db.MealCycles.FindAsync(cycleId);
            if (cycle == null)
            {
                TempData["ErrorMessage"] = "Cycle not found.";
                return RedirectToAction(nameof(Index));
            }

            cycle.Name = name ?? cycle.Name;
            cycle.StartDate = startDate;
            cycle.EndDate = endDate;
            cycle.CutoffTime = cutoffTime;
            cycle.OfficeSubsidyPercentage = subsidyPercentage;
            cycle.KhalaBill = khalaBill;

            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Global cycle rules updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateNewCycle(
            string name, 
            DateTime startDate, 
            DateTime endDate, 
            TimeSpan cutoffTime, 
            decimal subsidyPercentage)
        {
            // Deactivate existing active cycle
            var currentActive = await _db.MealCycles.FirstOrDefaultAsync(c => c.IsActive);
            if (currentActive != null)
            {
                currentActive.IsActive = false;
            }

            var newCycle = new MealCycle
            {
                Name = name,
                StartDate = startDate,
                EndDate = endDate,
                CutoffTime = cutoffTime,
                OfficeSubsidyPercentage = subsidyPercentage,
                KhalaBill = 0.0m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _db.MealCycles.Add(newCycle);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"New cycle '{name}' created and set as active!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignManager(int userId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            // Remove existing manager role
            var existingManagers = await _db.Users.Where(u => u.Role == UserRole.Manager).ToListAsync();
            foreach (var m in existingManagers)
            {
                m.Role = UserRole.Member;
            }

            user.Role = UserRole.Manager;
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"{user.FullName} is now assigned as Manager!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleMealEatingMember(int userId)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return Json(new { success = false, message = "User not found." });

            user.IsMealEatingMember = !user.IsMealEatingMember;
            await _db.SaveChangesAsync();

            return Json(new { 
                success = true, 
                isMealEating = user.IsMealEatingMember,
                message = user.IsMealEatingMember ? $"{user.FullName} is now counted in meal splits." : $"{user.FullName} excluded from meal splits."
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMember(string employeeId, string fullName, string email, string password, UserRole role, bool isMealEatingMember)
        {
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower() || u.EmployeeId.ToLower() == employeeId.ToLower()))
            {
                TempData["ErrorMessage"] = "A user with this Email or Employee ID already exists.";
                return RedirectToAction(nameof(Index));
            }

            var newUser = new User
            {
                EmployeeId = employeeId,
                FullName = fullName,
                Email = email,
                PasswordHash = DbInitializer.HashPassword(password ?? "Password123!"),
                Role = role,
                IsMealEatingMember = isMealEatingMember,
                CreatedAt = DateTime.UtcNow
            };

            _db.Users.Add(newUser);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Member '{fullName}' ({employeeId}) added successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
