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
    [Authorize]
    public class MenuController : Controller
    {
        private readonly OfficeMealDbContext _db;
        private readonly MealCalculationService _calcService;

        public MenuController(OfficeMealDbContext db, MealCalculationService calcService)
        {
            _db = db;
            _calcService = calcService;
        }

        public async Task<IActionResult> Index()
        {
            var cycle = _calcService.GetActiveCycle();
            var menuList = cycle != null
                ? await _db.WeeklyMenus.Where(m => m.MealCycleId == cycle.Id).OrderBy(m => m.DayOfWeek).ToListAsync()
                : new System.Collections.Generic.List<WeeklyMenu>();

            ViewBag.Cycle = cycle;
            return View(menuList);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Manager")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDayMenu(DayOfWeek dayOfWeek, string lunchDish, string specialItems)
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null)
            {
                TempData["ErrorMessage"] = "No active cycle found.";
                return RedirectToAction(nameof(Index));
            }

            var menuItem = await _db.WeeklyMenus.FirstOrDefaultAsync(m => m.MealCycleId == cycle.Id && m.DayOfWeek == dayOfWeek);
            if (menuItem == null)
            {
                menuItem = new WeeklyMenu
                {
                    MealCycleId = cycle.Id,
                    DayOfWeek = dayOfWeek,
                    LunchDish = lunchDish ?? string.Empty,
                    SpecialItems = specialItems ?? string.Empty,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.WeeklyMenus.Add(menuItem);
            }
            else
            {
                menuItem.LunchDish = lunchDish ?? string.Empty;
                menuItem.SpecialItems = specialItems ?? string.Empty;
                menuItem.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Menu for {dayOfWeek} updated successfully!";
            return RedirectToAction(nameof(Index));
        }
    }
}
