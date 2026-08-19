using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using OfficeMealApp.Models;

namespace OfficeMealApp.Data
{
    public static class DbInitializer
    {
        public static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }

        public static void Initialize(OfficeMealDbContext db)
        {
            db.Database.EnsureCreated();

            if (db.Users.Any())
            {
                return; // DB has been seeded
            }

            string defaultHash = HashPassword("Password123!");

            // 1. Create Users (22 people)
            var users = new List<User>
            {
                new User { EmployeeId = "EMP-001", FullName = "System Admin", Email = "admin@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Admin, IsMealEatingMember = false },
                new User { EmployeeId = "EMP-002", FullName = "Tariqul Islam (Manager)", Email = "manager@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Manager, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-003", FullName = "Rafiqul Alam (Assistant)", Email = "assistant@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsAssistantManager = true, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-004", FullName = "Abdur Rahim", Email = "rahim@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-005", FullName = "Abdul Karim", Email = "karim@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-006", FullName = "Tanvir Ahmed", Email = "tanvir@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-007", FullName = "Sumon Hossain", Email = "sumon@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-008", FullName = "Nayan Chowdhury", Email = "nayan@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-009", FullName = "Nusrat Jahan", Email = "nusrat@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-010", FullName = "Farhana Yasmin", Email = "farhana@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-011", FullName = "Faysal Mahmud", Email = "faysal@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-012", FullName = "Shakib Al Hasan", Email = "sakib@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-013", FullName = "Tamim Iqbal", Email = "tamim@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-014", FullName = "Mushfiqur Rahim", Email = "mushfiq@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-015", FullName = "Mahmudullah Riyad", Email = "mahmudullah@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-016", FullName = "Mustafizur Rahman", Email = "mustafiz@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-017", FullName = "Taskin Ahmed", Email = "taskin@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-018", FullName = "Shoriful Islam", Email = "shoriful@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-019", FullName = "Liton Das", Email = "liton@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-020", FullName = "Mehidy Hasan Miraz", Email = "mehidy@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-021", FullName = "Nurul Hasan Sohan", Email = "sohan@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true },
                new User { EmployeeId = "EMP-022", FullName = "Najmul Hossain Shanto", Email = "shanto@officemeal.com", PasswordHash = defaultHash, Role = UserRole.Member, IsMealEatingMember = true }
            };

            db.Users.AddRange(users);
            db.SaveChanges();

            // 2. Create Active Meal Cycle
            var cycle = new MealCycle
            {
                Name = "August 2026 Cycle (Aug 1 - Aug 25)",
                StartDate = new DateTime(2026, 8, 1),
                EndDate = new DateTime(2026, 8, 25),
                CutoffTime = new TimeSpan(10, 0, 0),
                OfficeSubsidyPercentage = 50.0m,
                KhalaBill = 3500.0m,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            db.MealCycles.Add(cycle);
            db.SaveChanges();

            // 3. Create Accounts
            var accounts = new List<Account>
            {
                new Account { Name = "Cash - Main Office Box", AccountType = "Cash", AccountNumber = "CASH-BOX-01" },
                new Account { Name = "Bank - City Bank Office Account", AccountType = "Bank", AccountNumber = "150-123456-001" },
                new Account { Name = "bKash - Manager Wallet", AccountType = "MobileBanking", AccountNumber = "01700112233" }
            };
            db.Accounts.AddRange(accounts);
            db.SaveChanges();

            // 4. Create Master Bazar Items
            var bazarItems = new List<BazarItemMaster>
            {
                new BazarItemMaster { Name = "Rui Fish (Fresh)", Category = "Fish & Meat" },
                new BazarItemMaster { Name = "Chicken (Sonali/Broiler)", Category = "Fish & Meat" },
                new BazarItemMaster { Name = "Beef (Local Cuts)", Category = "Fish & Meat" },
                new BazarItemMaster { Name = "Miniket Rice (25kg Bag)", Category = "Grocery" },
                new BazarItemMaster { Name = "Soyabean Oil (5 Liter)", Category = "Grocery" },
                new BazarItemMaster { Name = "Lentils / Musur Dal (5kg)", Category = "Grocery" },
                new BazarItemMaster { Name = "Assorted Vegetables", Category = "Vegetables" },
                new BazarItemMaster { Name = "Spices & Condiments", Category = "Grocery" },
                new BazarItemMaster { Name = "Egg (100 pcs)", Category = "Grocery", IsUserAdded = true }
            };
            db.BazarItemMasters.AddRange(bazarItems);
            db.SaveChanges();

            // 5. Create Weekly Patterns for all members
            foreach (var user in users)
            {
                db.WeeklyMealPatterns.Add(new WeeklyMealPattern
                {
                    UserId = user.Id,
                    Saturday = true,
                    Sunday = true,
                    Monday = true,
                    Tuesday = true,
                    Wednesday = true,
                    Thursday = true,
                    Friday = false // Friday off
                });
            }
            db.SaveChanges();

            // 6. Create Daily Meal Records for Aug 1 to Aug 19 (today is Aug 19)
            var managerUser = users.First(u => u.Role == UserRole.Manager);
            var eatingUsers = users.Where(u => u.IsMealEatingMember).ToList();

            for (int day = 1; day <= 19; day++)
            {
                var date = new DateTime(2026, 8, day);
                bool isFriday = date.DayOfWeek == DayOfWeek.Friday;

                foreach (var user in eatingUsers)
                {
                    // Random slight variation: mostly eating except Friday or occasional day off
                    bool isEating = !isFriday;
                    if (!isFriday && (user.Id + day) % 7 == 0)
                    {
                        isEating = false; // occasional off day
                    }

                    db.DailyMealRecords.Add(new DailyMealRecord
                    {
                        MealCycleId = cycle.Id,
                        UserId = user.Id,
                        Date = date,
                        MealType = "Lunch",
                        IsActiveMeal = isEating,
                        IsConfirmed = day < 19, // past days confirmed, today pending or confirmed
                        OverriddenBy = "PatternDefault",
                        LastModifiedById = managerUser.Id,
                        UpdatedAt = DateTime.UtcNow
                    });
                }
            }
            db.SaveChanges();

            // 7. Create Sample Cost Entries
            var cashAcc = accounts[0];
            var bankAcc = accounts[1];
            var bkashAcc = accounts[2];

            var ruiFish = bazarItems[0];
            var chicken = bazarItems[1];
            var rice = bazarItems[3];
            var oil = bazarItems[4];
            var veg = bazarItems[6];

            var costEntries = new List<CostEntry>
            {
                new CostEntry
                {
                    MealCycleId = cycle.Id,
                    CostType = CostType.Bazar,
                    BazarItemId = ruiFish.Id,
                    ItemName = ruiFish.Name,
                    Category = "Fish & Meat",
                    QuantityUnit = "6.5 kg",
                    Amount = 2450.0m,
                    Date = new DateTime(2026, 8, 2),
                    AccountId = cashAcc.Id,
                    Note = "Fresh Rui Fish from Karwan Bazar",
                    ReceiptUrl = "https://images.unsplash.com/photo-1534483509719-3feaee7c30da?w=600&auto=format&fit=crop&q=80",
                    CreatedById = managerUser.Id
                },
                new CostEntry
                {
                    MealCycleId = cycle.Id,
                    CostType = CostType.Bazar,
                    BazarItemId = rice.Id,
                    ItemName = rice.Name,
                    Category = "Grocery",
                    QuantityUnit = "2 Bags (50kg)",
                    Amount = 3600.0m,
                    Date = new DateTime(2026, 8, 3),
                    AccountId = bankAcc.Id,
                    Note = "Miniket Premium Rice",
                    ReceiptUrl = "https://images.unsplash.com/photo-1586201375761-83865001e31c?w=600&auto=format&fit=crop&q=80",
                    CreatedById = managerUser.Id
                },
                new CostEntry
                {
                    MealCycleId = cycle.Id,
                    CostType = CostType.Bazar,
                    BazarItemId = chicken.Id,
                    ItemName = chicken.Name,
                    Category = "Fish & Meat",
                    QuantityUnit = "8 kg",
                    Amount = 2240.0m,
                    Date = new DateTime(2026, 8, 6),
                    AccountId = bkashAcc.Id,
                    Note = "Sonali Chicken for Thursday lunch",
                    ReceiptUrl = "https://images.unsplash.com/photo-1604503468506-a8da13d82791?w=600&auto=format&fit=crop&q=80",
                    CreatedById = managerUser.Id
                },
                new CostEntry
                {
                    MealCycleId = cycle.Id,
                    CostType = CostType.Bazar,
                    BazarItemId = oil.Id,
                    ItemName = oil.Name,
                    Category = "Grocery",
                    QuantityUnit = "2 Cans (10L)",
                    Amount = 1780.0m,
                    Date = new DateTime(2026, 8, 8),
                    AccountId = cashAcc.Id,
                    Note = "Rupchanda Soyabean Oil",
                    CreatedById = managerUser.Id
                },
                new CostEntry
                {
                    MealCycleId = cycle.Id,
                    CostType = CostType.Bazar,
                    BazarItemId = veg.Id,
                    ItemName = veg.Name,
                    Category = "Vegetables",
                    QuantityUnit = "Weekly Lot",
                    Amount = 1420.0m,
                    Date = new DateTime(2026, 8, 12),
                    AccountId = cashAcc.Id,
                    Note = "Potol, Potato, Tomato, Green Chili, Onion",
                    CreatedById = managerUser.Id
                },
                new CostEntry
                {
                    MealCycleId = cycle.Id,
                    CostType = CostType.Other,
                    ItemName = "LP Gas Cylinder Refill",
                    Category = "Gas",
                    QuantityUnit = "1 Cylinder",
                    Amount = 1450.0m,
                    Date = new DateTime(2026, 8, 5),
                    AccountId = cashAcc.Id,
                    Note = "Beximco LP Gas 12kg cylinder refill",
                    CreatedById = managerUser.Id
                },
                new CostEntry
                {
                    MealCycleId = cycle.Id,
                    CostType = CostType.Other,
                    ItemName = "Kitchen Cleaning Supplies",
                    Category = "Cleaning",
                    QuantityUnit = "1 Pack",
                    Amount = 650.0m,
                    Date = new DateTime(2026, 8, 10),
                    AccountId = cashAcc.Id,
                    Note = "Dishwashing liquid, scrubbers, towels",
                    CreatedById = managerUser.Id
                }
            };

            db.CostEntries.AddRange(costEntries);
            db.SaveChanges();

            // 8. Create Sample Member Payments (Deposits)
            var deposits = new List<MemberPayment>();
            foreach (var u in eatingUsers)
            {
                // Deposit 1000 TK for each member into cash or bank
                deposits.Add(new MemberPayment
                {
                    MealCycleId = cycle.Id,
                    UserId = u.Id,
                    AccountId = (u.Id % 2 == 0) ? cashAcc.Id : bankAcc.Id,
                    PaymentType = PaymentType.Deposit,
                    Amount = 1000.0m,
                    Date = new DateTime(2026, 8, 1),
                    Note = "Advance meal cycle deposit",
                    RecordedById = managerUser.Id
                });
            }
            db.MemberPayments.AddRange(deposits);
            db.SaveChanges();

            // 9. Create Weekly Menu
            var menuItems = new List<WeeklyMenu>
            {
                new WeeklyMenu { MealCycleId = cycle.Id, DayOfWeek = DayOfWeek.Saturday, LunchDish = "Rui Fish Curry, Fried Potato, Tok Dal & Rice", SpecialItems = "Salad & Lemon" },
                new WeeklyMenu { MealCycleId = cycle.Id, DayOfWeek = DayOfWeek.Sunday, LunchDish = "Chicken Kosha, Mixed Vegetable & Dense Lentil Dal", SpecialItems = "Green Chili" },
                new WeeklyMenu { MealCycleId = cycle.Id, DayOfWeek = DayOfWeek.Monday, LunchDish = "Egg Bhuna, Begun Bhorta & Tomato Dal", SpecialItems = "Cucumber Slices" },
                new WeeklyMenu { MealCycleId = cycle.Id, DayOfWeek = DayOfWeek.Tuesday, LunchDish = "Beef Bhuna, Chana Dal & Steamed Rice", SpecialItems = "Salad" },
                new WeeklyMenu { MealCycleId = cycle.Id, DayOfWeek = DayOfWeek.Wednesday, LunchDish = "Tilapia Fish Fry, Lau-Chingri & Patla Dal", SpecialItems = "Lemon" },
                new WeeklyMenu { MealCycleId = cycle.Id, DayOfWeek = DayOfWeek.Thursday, LunchDish = "Chicken Biryani / Tehari & Borhani", SpecialItems = "Special Thursday Lunch" },
                new WeeklyMenu { MealCycleId = cycle.Id, DayOfWeek = DayOfWeek.Friday, LunchDish = "Weekend Holiday (Office Closed)", SpecialItems = "N/A" }
            };
            db.WeeklyMenus.AddRange(menuItems);
            db.SaveChanges();

            // 10. Audit Log
            db.AuditLogs.Add(new AuditLog
            {
                UserId = managerUser.Id,
                Action = "Cycle Initialized",
                Details = "August 2026 Meal Cycle initialized with 22 members.",
                Timestamp = DateTime.UtcNow
            });
            db.SaveChanges();
        }
    }
}
