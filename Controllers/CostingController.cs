using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeMealApp.Data;
using OfficeMealApp.Models;
using OfficeMealApp.Services;

namespace OfficeMealApp.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class CostingController : Controller
    {
        private readonly OfficeMealDbContext _db;
        private readonly MealCalculationService _calcService;

        public CostingController(OfficeMealDbContext db, MealCalculationService calcService)
        {
            _db = db;
            _calcService = calcService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public async Task<IActionResult> Index()
        {
            var cycle = _calcService.GetActiveCycle();
            var summary = _calcService.GetCycleFinancialSummary(cycle?.Id);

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

            var bazarItems = await _db.BazarItemMasters
                .Where(b => b.IsActive)
                .OrderBy(b => b.Name)
                .ToListAsync();

            var accounts = await _db.Accounts
                .Where(a => a.IsActive)
                .OrderBy(a => a.Name)
                .ToListAsync();

            ViewBag.Cycle = cycle;
            ViewBag.Summary = summary;
            ViewBag.CostEntries = costEntries;
            ViewBag.BazarItems = bazarItems;
            ViewBag.Accounts = accounts;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBazarCost(
            int? bazarItemId, 
            string? customItemName, 
            decimal amount, 
            string quantityUnit, 
            DateTime date, 
            int accountId, 
            string note, 
            IFormFile? receiptFile, 
            string? receiptUrl)
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null)
            {
                TempData["ErrorMessage"] = "No active cycle found.";
                return RedirectToAction(nameof(Index));
            }

            string itemName = string.Empty;
            int? finalBazarItemId = bazarItemId;

            // Inline Bazar Item Creation Logic
            if (!string.IsNullOrWhiteSpace(customItemName))
            {
                var existingItem = await _db.BazarItemMasters
                    .FirstOrDefaultAsync(b => b.Name.ToLower() == customItemName.Trim().ToLower());

                if (existingItem != null)
                {
                    finalBazarItemId = existingItem.Id;
                    itemName = existingItem.Name;
                }
                else
                {
                    // Auto-create new master item
                    var newItem = new BazarItemMaster
                    {
                        Name = customItemName.Trim(),
                        Category = "Grocery",
                        IsUserAdded = true,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    _db.BazarItemMasters.Add(newItem);
                    await _db.SaveChangesAsync();

                    finalBazarItemId = newItem.Id;
                    itemName = newItem.Name;
                }
            }
            else if (bazarItemId.HasValue)
            {
                var masterItem = await _db.BazarItemMasters.FindAsync(bazarItemId.Value);
                if (masterItem != null)
                {
                    itemName = masterItem.Name;
                }
            }

            if (string.IsNullOrWhiteSpace(itemName))
            {
                TempData["ErrorMessage"] = "Please select an existing item or enter a custom item name.";
                return RedirectToAction(nameof(Index));
            }

            string filePath = string.Empty;
            if (receiptFile != null && receiptFile.Length > 0)
            {
                string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "receipts");
                Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(receiptFile.FileName)}";
                filePath = Path.Combine("uploads", "receipts", uniqueFileName);
                string fullPath = Path.Combine(uploadsFolder, uniqueFileName);

                using var stream = new FileStream(fullPath, FileMode.Create);
                await receiptFile.CopyToAsync(stream);
            }

            var entry = new CostEntry
            {
                MealCycleId = cycle.Id,
                CostType = CostType.Bazar,
                BazarItemId = finalBazarItemId,
                ItemName = itemName,
                Category = "Bazar",
                QuantityUnit = quantityUnit ?? string.Empty,
                Amount = amount,
                Date = date,
                AccountId = accountId,
                Note = note ?? string.Empty,
                ReceiptFilePath = filePath,
                ReceiptUrl = receiptUrl ?? string.Empty,
                CreatedById = CurrentUserId,
                CreatedAt = DateTime.UtcNow
            };

            _db.CostEntries.Add(entry);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Bazar cost for '{itemName}' ({amount:N2} TK) added successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateKhalaBill(decimal khalaBill)
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null)
            {
                TempData["ErrorMessage"] = "No active cycle found.";
                return RedirectToAction(nameof(Index));
            }

            cycle.KhalaBill = khalaBill;
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Khala (cook) bill updated to {khalaBill:N2} TK for this cycle!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddOtherCost(
            string itemName, 
            string category, 
            decimal amount, 
            DateTime date, 
            int accountId, 
            string note, 
            IFormFile? receiptFile, 
            string? receiptUrl)
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null)
            {
                TempData["ErrorMessage"] = "No active cycle found.";
                return RedirectToAction(nameof(Index));
            }

            string filePath = string.Empty;
            if (receiptFile != null && receiptFile.Length > 0)
            {
                string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "receipts");
                Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(receiptFile.FileName)}";
                filePath = Path.Combine("uploads", "receipts", uniqueFileName);
                string fullPath = Path.Combine(uploadsFolder, uniqueFileName);

                using var stream = new FileStream(fullPath, FileMode.Create);
                await receiptFile.CopyToAsync(stream);
            }

            var entry = new CostEntry
            {
                MealCycleId = cycle.Id,
                CostType = CostType.Other,
                ItemName = itemName,
                Category = category ?? "Misc",
                Amount = amount,
                Date = date,
                AccountId = accountId,
                Note = note ?? string.Empty,
                ReceiptFilePath = filePath,
                ReceiptUrl = receiptUrl ?? string.Empty,
                CreatedById = CurrentUserId,
                CreatedAt = DateTime.UtcNow
            };

            _db.CostEntries.Add(entry);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Other cost '{itemName}' ({amount:N2} TK) added successfully!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCost(int id)
        {
            var entry = await _db.CostEntries.FindAsync(id);
            if (entry == null) return Json(new { success = false, message = "Entry not found." });

            _db.CostEntries.Remove(entry);
            await _db.SaveChangesAsync();

            return Json(new { success = true, message = "Cost entry deleted." });
        }
    }
}
