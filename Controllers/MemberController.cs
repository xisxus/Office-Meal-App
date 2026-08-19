using System;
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
    [Authorize]
    public class MemberController : Controller
    {
        private readonly OfficeMealDbContext _db;
        private readonly MealCalculationService _calcService;

        public MemberController(OfficeMealDbContext db, MealCalculationService calcService)
        {
            _db = db;
            _calcService = calcService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public async Task<IActionResult> Index()
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user == null) return RedirectToAction("Login", "Auth");

            var cycle = _calcService.GetActiveCycle();
            var financialSummary = _calcService.GetCycleFinancialSummary(cycle?.Id);
            var memberSummary = financialSummary.MemberSummaries.FirstOrDefault(m => m.UserId == CurrentUserId) 
                                ?? new MemberSummaryDto { UserId = CurrentUserId, FullName = user.FullName };

            var today = DateTime.Today;
            var todayRecord = cycle != null 
                ? await _db.DailyMealRecords.FirstOrDefaultAsync(r => r.MealCycleId == cycle.Id && r.UserId == CurrentUserId && r.Date.Date == today)
                : null;

            // Today's team meal sheet (all eating members)
            var teamMembers = await _db.Users.Where(u => u.IsMealEatingMember).OrderBy(u => u.EmployeeId).ToListAsync();
            var teamTodayRecords = cycle != null
                ? await _db.DailyMealRecords.Where(r => r.MealCycleId == cycle.Id && r.Date.Date == today).ToListAsync()
                : new System.Collections.Generic.List<DailyMealRecord>();

            // Cutoff evaluation (e.g. 11:00 AM)
            bool isPastCutoff = false;
            if (cycle != null)
            {
                var cutoffDateTime = today.Add(cycle.CutoffTime);
                isPastCutoff = DateTime.Now > cutoffDateTime;
            }

            // Weekly Pattern
            var pattern = await _db.WeeklyMealPatterns.FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
            if (pattern == null)
            {
                pattern = new WeeklyMealPattern { UserId = CurrentUserId };
                _db.WeeklyMealPatterns.Add(pattern);
                await _db.SaveChangesAsync();
            }

            // Food Menu
            var menu = cycle != null 
                ? await _db.WeeklyMenus.Where(m => m.MealCycleId == cycle.Id).OrderBy(m => m.DayOfWeek).ToListAsync()
                : new System.Collections.Generic.List<WeeklyMenu>();

            // Personal History
            var history = cycle != null
                ? await _db.DailyMealRecords
                    .Where(r => r.MealCycleId == cycle.Id && r.UserId == CurrentUserId)
                    .OrderByDescending(r => r.Date)
                    .ToListAsync()
                : new System.Collections.Generic.List<DailyMealRecord>();

            ViewBag.User = user;
            ViewBag.Cycle = cycle;
            ViewBag.FinancialSummary = financialSummary;
            ViewBag.MemberSummary = memberSummary;
            ViewBag.TodayRecord = todayRecord;
            ViewBag.TeamMembers = teamMembers;
            ViewBag.TeamTodayRecords = teamTodayRecords;
            ViewBag.IsPastCutoff = isPastCutoff;
            ViewBag.Pattern = pattern;
            ViewBag.Menu = menu;
            ViewBag.History = history;

            return View();
        }

        // New Member Bazar & Expense Transparency View
        public async Task<IActionResult> BazarList()
        {
            var cycle = _calcService.GetActiveCycle();
            var financialSummary = _calcService.GetCycleFinancialSummary(cycle?.Id);

            var costEntries = cycle != null
                ? await _db.CostEntries
                    .Include(c => c.BazarItem)
                    .Include(c => c.Account)
                    .Include(c => c.CreatedBy)
                    .Where(c => c.MealCycleId == cycle.Id)
                    .OrderByDescending(c => c.Date)
                    .ThenByDescending(c => c.Id)
                    .ToListAsync()
                : new System.Collections.Generic.List<CostEntry>();

            ViewBag.Cycle = cycle;
            ViewBag.FinancialSummary = financialSummary;
            return View(costEntries);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleTodayMeal(bool isEating)
        {
            var user = await _db.Users.FindAsync(CurrentUserId);
            if (user == null || !user.IsMealEatingMember)
            {
                return Json(new { success = false, message = "Only meal-eating members can toggle meals." });
            }

            var cycle = _calcService.GetActiveCycle();
            if (cycle == null)
            {
                return Json(new { success = false, message = "No active meal cycle found." });
            }

            var today = DateTime.Today;
            var cutoffDateTime = today.Add(cycle.CutoffTime);

            // Cutoff rule check: Members cannot switch OFF after cutoff time
            if (DateTime.Now > cutoffDateTime && !isEating)
            {
                return Json(new { 
                    success = false, 
                    isLocked = true,
                    message = $"Cutoff time ({cycle.CutoffTime:hh\\:mm}) has passed for today. You cannot switch your meal OFF after cutoff." 
                });
            }

            var record = await _db.DailyMealRecords.FirstOrDefaultAsync(r => r.MealCycleId == cycle.Id && r.UserId == CurrentUserId && r.Date.Date == today);
            if (record == null)
            {
                record = new DailyMealRecord
                {
                    MealCycleId = cycle.Id,
                    UserId = CurrentUserId,
                    Date = today,
                    MealType = "Lunch",
                    IsActiveMeal = isEating,
                    IsConfirmed = false,
                    OverriddenBy = "Self",
                    LastModifiedById = CurrentUserId,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.DailyMealRecords.Add(record);
            }
            else
            {
                record.IsActiveMeal = isEating;
                record.OverriddenBy = "Self";
                record.LastModifiedById = CurrentUserId;
                record.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            var updatedSummary = _calcService.GetCycleFinancialSummary(cycle.Id);
            var mySummary = updatedSummary.MemberSummaries.FirstOrDefault(m => m.UserId == CurrentUserId);

            return Json(new { 
                success = true, 
                isEating = record.IsActiveMeal,
                message = isEating ? "Your meal for today is toggled ON! 🍽️" : "Your meal for today is toggled OFF.",
                newMemberRate = updatedSummary.MemberMealRate,
                totalMeals = mySummary?.TotalMealsCount ?? 0,
                accruedCost = mySummary?.AccruedCost ?? 0,
                netDue = mySummary?.NetDue ?? 0
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePattern(WeeklyMealPattern pattern)
        {
            var existing = await _db.WeeklyMealPatterns.FirstOrDefaultAsync(p => p.UserId == CurrentUserId);
            if (existing == null)
            {
                pattern.UserId = CurrentUserId;
                _db.WeeklyMealPatterns.Add(pattern);
            }
            else
            {
                existing.Saturday = pattern.Saturday;
                existing.Sunday = pattern.Sunday;
                existing.Monday = pattern.Monday;
                existing.Tuesday = pattern.Tuesday;
                existing.Wednesday = pattern.Wednesday;
                existing.Thursday = pattern.Thursday;
                existing.Friday = pattern.Friday;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            TempData["SuccessMessage"] = "Weekly recurring meal pattern updated successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}
