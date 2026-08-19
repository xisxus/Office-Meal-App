using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeMealApp.Data;
using OfficeMealApp.Models;
using OfficeMealApp.Services;

namespace OfficeMealApp.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class ManagerController : Controller
    {
        private readonly OfficeMealDbContext _db;
        private readonly MealCalculationService _calcService;

        public ManagerController(OfficeMealDbContext db, MealCalculationService calcService)
        {
            _db = db;
            _calcService = calcService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public async Task<IActionResult> Index()
        {
            var cycle = _calcService.GetActiveCycle();
            var summary = _calcService.GetCycleFinancialSummary(cycle?.Id);

            var today = DateTime.Today;
            var members = await _db.Users.Where(u => u.IsMealEatingMember).OrderBy(u => u.EmployeeId).ToListAsync();

            var todayRecords = cycle != null
                ? await _db.DailyMealRecords
                    .Where(r => r.MealCycleId == cycle.Id && r.Date.Date == today)
                    .ToListAsync()
                : new List<DailyMealRecord>();

            var recentCosts = cycle != null
                ? await _db.CostEntries
                    .Include(c => c.Account)
                    .Include(c => c.CreatedBy)
                    .Where(c => c.MealCycleId == cycle.Id)
                    .OrderByDescending(c => c.Date)
                    .ThenByDescending(c => c.Id)
                    .Take(10)
                    .ToListAsync()
                : new List<CostEntry>();

            var assistantManagers = await _db.Users.Where(u => u.IsAssistantManager).ToListAsync();

            ViewBag.Cycle = cycle;
            ViewBag.Summary = summary;
            ViewBag.Today = today;
            ViewBag.Members = members;
            ViewBag.TodayRecords = todayRecords;
            ViewBag.RecentCosts = recentCosts;
            ViewBag.AssistantManagers = assistantManagers;

            return View();
        }

        // Full 30-Day Month Meal Sheet View
        public async Task<IActionResult> MonthSheet()
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null)
            {
                TempData["ErrorMessage"] = "No active meal cycle found.";
                return RedirectToAction(nameof(Index));
            }

            var members = await _db.Users.Where(u => u.IsMealEatingMember).OrderBy(u => u.EmployeeId).ToListAsync();
            
            // Build date list from StartDate to EndDate
            var dateList = new List<DateTime>();
            for (var d = cycle.StartDate.Date; d <= cycle.EndDate.Date; d = d.AddDays(1))
            {
                dateList.Add(d);
            }

            var allCycleRecords = await _db.DailyMealRecords
                .Where(r => r.MealCycleId == cycle.Id)
                .ToListAsync();

            var summary = _calcService.GetCycleFinancialSummary(cycle.Id);

            ViewBag.Cycle = cycle;
            ViewBag.Members = members;
            ViewBag.DateList = dateList;
            ViewBag.AllCycleRecords = allCycleRecords;
            ViewBag.Summary = summary;

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ToggleCellMeal(int userId, DateTime date, bool isEating)
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null) return Json(new { success = false, message = "No active cycle." });

            var record = await _db.DailyMealRecords
                .FirstOrDefaultAsync(r => r.MealCycleId == cycle.Id && r.UserId == userId && r.Date.Date == date.Date);

            if (record == null)
            {
                record = new DailyMealRecord
                {
                    MealCycleId = cycle.Id,
                    UserId = userId,
                    Date = date.Date,
                    MealType = "Lunch",
                    IsActiveMeal = isEating,
                    IsConfirmed = true,
                    OverriddenBy = "Manager",
                    LastModifiedById = CurrentUserId,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.DailyMealRecords.Add(record);
            }
            else
            {
                record.IsActiveMeal = isEating;
                record.IsConfirmed = true;
                record.OverriddenBy = "Manager";
                record.LastModifiedById = CurrentUserId;
                record.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            var updatedSummary = _calcService.GetCycleFinancialSummary(cycle.Id);

            return Json(new { 
                success = true, 
                isEating = record.IsActiveMeal,
                totalMealsServed = updatedSummary.TotalMealsServed,
                grossMealRate = updatedSummary.GrossMealRate,
                memberMealRate = updatedSummary.MemberMealRate,
                message = "Meal status updated."
            });
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmAllTodayMeals()
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null) return Json(new { success = false, message = "No active cycle." });

            var today = DateTime.Today;
            var records = await _db.DailyMealRecords
                .Where(r => r.MealCycleId == cycle.Id && r.Date.Date == today)
                .ToListAsync();

            foreach (var r in records)
            {
                r.IsConfirmed = true;
                r.LastModifiedById = CurrentUserId;
                r.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            return Json(new { success = true, message = "All daily meal records confirmed for today!" });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleMemberMeal(int userId, bool isEating)
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null) return Json(new { success = false, message = "No active cycle." });

            var today = DateTime.Today;
            return await ToggleCellMeal(userId, today, isEating);
        }

        [HttpPost]
        public async Task<IActionResult> HandoverManagerRole(int targetUserId, string note)
        {
            var currentManager = await _db.Users.FindAsync(CurrentUserId);
            var newManager = await _db.Users.FindAsync(targetUserId);

            if (currentManager == null || newManager == null)
            {
                TempData["ErrorMessage"] = "User not found for manager handover.";
                return RedirectToAction(nameof(Index));
            }

            var cycle = _calcService.GetActiveCycle();
            if (cycle == null)
            {
                TempData["ErrorMessage"] = "No active cycle.";
                return RedirectToAction(nameof(Index));
            }

            currentManager.Role = UserRole.Member;
            newManager.Role = UserRole.Manager;

            var log = new ManagerHandoverLog
            {
                MealCycleId = cycle.Id,
                FromUserId = currentManager.Id,
                ToUserId = newManager.Id,
                HandoverDate = DateTime.UtcNow,
                Note = string.IsNullOrWhiteSpace(note) ? "Self-service manager handover" : note
            };
            _db.ManagerHandoverLogs.Add(log);

            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Manager role successfully handed over to {newManager.FullName}!";
            return RedirectToAction("Login", "Auth");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleAssistantManager(int userId, bool isAssistant)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return Json(new { success = false, message = "User not found." });

            user.IsAssistantManager = isAssistant;
            await _db.SaveChangesAsync();

            return Json(new { success = true, message = $"{user.FullName} assistant manager status updated." });
        }
    }
}
