using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using OfficeMealApp.Data;
using OfficeMealApp.Models;

namespace OfficeMealApp.Services
{
    public class MemberSummaryDto
    {
        public int UserId { get; set; }
        public string EmployeeId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public bool IsMealEatingMember { get; set; }
        public bool IsAssistantManager { get; set; }
        public int TotalMealsCount { get; set; }
        public decimal MemberRate { get; set; }
        public decimal AccruedCost { get; set; }
        public decimal TotalDeposits { get; set; }
        public decimal WalletBalance { get; set; }
        public decimal NetDue { get; set; } // >0 owes money, <0 credit
    }

    public class AccountSummaryDto
    {
        public int AccountId { get; set; }
        public string AccountName { get; set; } = string.Empty;
        public string AccountType { get; set; } = string.Empty;
        public string AccountNumber { get; set; } = string.Empty;
        public decimal TotalDepositsIn { get; set; }
        public decimal TotalExpensesOut { get; set; }
        public decimal CurrentBalance { get; set; }
    }

    public class CycleFinancialSummaryDto
    {
        public int CycleId { get; set; }
        public string CycleName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public TimeSpan CutoffTime { get; set; }
        public decimal SubsidyPercentage { get; set; }
        public decimal TotalBazarCost { get; set; }
        public decimal KhalaBill { get; set; }
        public decimal TotalOtherCost { get; set; }
        public decimal TotalCycleCost { get; set; }
        public int TotalMealsServed { get; set; }
        public decimal GrossMealRate { get; set; }
        public decimal MemberMealRate { get; set; }
        public decimal OfficeMealRate { get; set; }
        public decimal TotalOfficeSubsidyAmount { get; set; }
        public decimal TotalMemberShareAmount { get; set; }
        public decimal TotalDepositsCollected { get; set; }
        public decimal TotalOutstandingDues { get; set; }
        public List<MemberSummaryDto> MemberSummaries { get; set; } = new();
        public List<AccountSummaryDto> AccountSummaries { get; set; } = new();
    }

    public class MealCalculationService
    {
        private readonly OfficeMealDbContext _db;

        public MealCalculationService(OfficeMealDbContext db)
        {
            _db = db;
        }

        public MealCycle? GetActiveCycle()
        {
            return _db.MealCycles.FirstOrDefault(c => c.IsActive) ?? _db.MealCycles.OrderByDescending(c => c.Id).FirstOrDefault();
        }

        public CycleFinancialSummaryDto GetCycleFinancialSummary(int? cycleId = null)
        {
            var cycle = cycleId.HasValue 
                ? _db.MealCycles.FirstOrDefault(c => c.Id == cycleId.Value) 
                : GetActiveCycle();

            if (cycle == null)
            {
                return new CycleFinancialSummaryDto();
            }

            var costEntries = _db.CostEntries
                .Where(c => c.MealCycleId == cycle.Id)
                .ToList();

            decimal totalBazar = costEntries.Where(c => c.CostType == CostType.Bazar).Sum(c => c.Amount);
            decimal khalaBill = cycle.KhalaBill;
            decimal totalOther = costEntries.Where(c => c.CostType == CostType.Other).Sum(c => c.Amount);

            decimal totalCycleCost = totalBazar + khalaBill + totalOther;

            // Only count active meals for members where IsMealEatingMember = true
            var mealEatingUserIds = _db.Users.Where(u => u.IsMealEatingMember).Select(u => u.Id).ToHashSet();

            var activeMealRecords = _db.DailyMealRecords
                .Where(r => r.MealCycleId == cycle.Id && r.IsActiveMeal && mealEatingUserIds.Contains(r.UserId))
                .ToList();

            int totalMealsServed = activeMealRecords.Count;

            decimal grossMealRate = totalMealsServed > 0 ? totalCycleCost / totalMealsServed : 0m;
            decimal subsidyRatio = cycle.OfficeSubsidyPercentage / 100.0m;
            decimal officeMealRate = grossMealRate * subsidyRatio;
            decimal memberMealRate = grossMealRate * (1.0m - subsidyRatio);

            decimal totalOfficeSubsidy = totalMealsServed * officeMealRate;
            decimal totalMemberShare = totalMealsServed * memberMealRate;

            // Payments in this cycle
            var payments = _db.MemberPayments
                .Where(p => p.MealCycleId == cycle.Id)
                .ToList();

            decimal totalDepositsCollected = payments.Sum(p => p.Amount);

            // Member Summaries
            var users = _db.Users.OrderBy(u => u.EmployeeId).ToList();
            var memberSummaries = new List<MemberSummaryDto>();

            foreach (var user in users)
            {
                int userMealsCount = activeMealRecords.Count(r => r.UserId == user.Id);
                decimal userAccruedCost = user.IsMealEatingMember ? (userMealsCount * memberMealRate) : 0m;
                decimal userDeposits = payments.Where(p => p.UserId == user.Id).Sum(p => p.Amount);
                decimal netDue = userAccruedCost - userDeposits;

                memberSummaries.Add(new MemberSummaryDto
                {
                    UserId = user.Id,
                    EmployeeId = user.EmployeeId,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = user.Role,
                    IsMealEatingMember = user.IsMealEatingMember,
                    IsAssistantManager = user.IsAssistantManager,
                    TotalMealsCount = userMealsCount,
                    MemberRate = Math.Round(memberMealRate, 2),
                    AccruedCost = Math.Round(userAccruedCost, 2),
                    TotalDeposits = Math.Round(userDeposits, 2),
                    WalletBalance = user.WalletBalance,
                    NetDue = Math.Round(netDue, 2)
                });
            }

            decimal totalOutstandingDues = memberSummaries.Where(m => m.NetDue > 0).Sum(m => m.NetDue);

            // Accounts Summaries
            var accounts = _db.Accounts.Where(a => a.IsActive).ToList();
            var accountSummaries = new List<AccountSummaryDto>();

            foreach (var acc in accounts)
            {
                decimal depIn = payments.Where(p => p.AccountId == acc.Id).Sum(p => p.Amount);
                decimal expOut = costEntries.Where(c => c.AccountId == acc.Id).Sum(c => c.Amount);
                decimal balance = depIn - expOut;

                accountSummaries.Add(new AccountSummaryDto
                {
                    AccountId = acc.Id,
                    AccountName = acc.Name,
                    AccountType = acc.AccountType,
                    AccountNumber = acc.AccountNumber,
                    TotalDepositsIn = Math.Round(depIn, 2),
                    TotalExpensesOut = Math.Round(expOut, 2),
                    CurrentBalance = Math.Round(balance, 2)
                });
            }

            return new CycleFinancialSummaryDto
            {
                CycleId = cycle.Id,
                CycleName = cycle.Name,
                StartDate = cycle.StartDate,
                EndDate = cycle.EndDate,
                CutoffTime = cycle.CutoffTime,
                SubsidyPercentage = cycle.OfficeSubsidyPercentage,
                TotalBazarCost = Math.Round(totalBazar, 2),
                KhalaBill = Math.Round(khalaBill, 2),
                TotalOtherCost = Math.Round(totalOther, 2),
                TotalCycleCost = Math.Round(totalCycleCost, 2),
                TotalMealsServed = totalMealsServed,
                GrossMealRate = Math.Round(grossMealRate, 2),
                MemberMealRate = Math.Round(memberMealRate, 2),
                OfficeMealRate = Math.Round(officeMealRate, 2),
                TotalOfficeSubsidyAmount = Math.Round(totalOfficeSubsidy, 2),
                TotalMemberShareAmount = Math.Round(totalMemberShare, 2),
                TotalDepositsCollected = Math.Round(totalDepositsCollected, 2),
                TotalOutstandingDues = Math.Round(totalOutstandingDues, 2),
                MemberSummaries = memberSummaries,
                AccountSummaries = accountSummaries
            };
        }
    }
}
