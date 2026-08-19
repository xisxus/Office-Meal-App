using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeMealApp.Data;
using OfficeMealApp.Models;

namespace OfficeMealApp.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class BazarMasterController : Controller
    {
        private readonly OfficeMealDbContext _db;

        public BazarMasterController(OfficeMealDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var items = await _db.BazarItemMasters
                .OrderByDescending(b => b.IsActive)
                .ThenBy(b => b.Name)
                .ToListAsync();

            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddItem(string name, string category)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Item name is required.";
                return RedirectToAction(nameof(Index));
            }

            var existing = await _db.BazarItemMasters.FirstOrDefaultAsync(b => b.Name.ToLower() == name.Trim().ToLower());
            if (existing != null)
            {
                TempData["ErrorMessage"] = $"Item '{name}' already exists in the master list.";
                return RedirectToAction(nameof(Index));
            }

            var item = new BazarItemMaster
            {
                Name = name.Trim(),
                Category = category ?? "Grocery",
                IsUserAdded = false,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _db.BazarItemMasters.Add(item);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Item '{name}' added to master list.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var item = await _db.BazarItemMasters.FindAsync(id);
            if (item == null) return Json(new { success = false, message = "Item not found." });

            item.IsActive = !item.IsActive;
            await _db.SaveChangesAsync();

            return Json(new { 
                success = true, 
                isActive = item.IsActive, 
                message = item.IsActive ? $"'{item.Name}' activated." : $"'{item.Name}' deactivated." 
            });
        }
    }
}
