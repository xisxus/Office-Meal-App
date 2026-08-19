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
    [Authorize(Roles = "Admin,Manager")]
    public class AccountPaymentController : Controller
    {
        private readonly OfficeMealDbContext _db;
        private readonly MealCalculationService _calcService;

        public AccountPaymentController(OfficeMealDbContext db, MealCalculationService calcService)
        {
            _db = db;
            _calcService = calcService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public async Task<IActionResult> Index()
        {
            var cycle = _calcService.GetActiveCycle();
            var summary = _calcService.GetCycleFinancialSummary(cycle?.Id);

            var accounts = await _db.Accounts.Where(a => a.IsActive).ToListAsync();
            var members = await _db.Users.OrderBy(u => u.EmployeeId).ToListAsync();

            var recentPayments = cycle != null
                ? await _db.MemberPayments
                    .Include(p => p.User)
                    .Include(p => p.Account)
                    .Include(p => p.RecordedBy)
                    .Where(p => p.MealCycleId == cycle.Id)
                    .OrderByDescending(p => p.Date)
                    .ThenByDescending(p => p.Id)
                    .Take(20)
                    .ToListAsync()
                : new System.Collections.Generic.List<MemberPayment>();

            ViewBag.Cycle = cycle;
            ViewBag.Summary = summary;
            ViewBag.Accounts = accounts;
            ViewBag.Members = members;
            ViewBag.RecentPayments = recentPayments;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordPayment(
            int userId, 
            int accountId, 
            PaymentType paymentType, 
            decimal amount, 
            DateTime date, 
            string note)
        {
            var cycle = _calcService.GetActiveCycle();
            if (cycle == null)
            {
                TempData["ErrorMessage"] = "No active cycle found.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _db.Users.FindAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "Member not found.";
                return RedirectToAction(nameof(Index));
            }

            var payment = new MemberPayment
            {
                MealCycleId = cycle.Id,
                UserId = userId,
                AccountId = accountId,
                PaymentType = paymentType,
                Amount = amount,
                Date = date,
                Note = note ?? string.Empty,
                RecordedById = CurrentUserId,
                CreatedAt = DateTime.UtcNow
            };

            _db.MemberPayments.Add(payment);

            // Update user wallet balance
            user.WalletBalance += amount;

            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Payment/Deposit of {amount:N2} TK recorded for {user.FullName}. Wallet balance updated!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAccount(string name, string accountType, string accountNumber)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Account name is required.";
                return RedirectToAction(nameof(Index));
            }

            var account = new Account
            {
                Name = name.Trim(),
                AccountType = accountType ?? "Cash",
                AccountNumber = accountNumber ?? string.Empty,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _db.Accounts.Add(account);
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Account '{name}' created successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
