using Microsoft.EntityFrameworkCore;
using OfficeMealApp.Models;

namespace OfficeMealApp.Data
{
    public class OfficeMealDbContext : DbContext
    {
        public OfficeMealDbContext(DbContextOptions<OfficeMealDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<MealCycle> MealCycles { get; set; }
        public DbSet<BazarItemMaster> BazarItemMasters { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<CostEntry> CostEntries { get; set; }
        public DbSet<WeeklyMealPattern> WeeklyMealPatterns { get; set; }
        public DbSet<DailyMealRecord> DailyMealRecords { get; set; }
        public DbSet<MemberPayment> MemberPayments { get; set; }
        public DbSet<WeeklyMenu> WeeklyMenus { get; set; }
        public DbSet<ManagerHandoverLog> ManagerHandoverLogs { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // CostEntry decimal precision
            modelBuilder.Entity<CostEntry>()
                .Property(c => c.Amount)
                .HasConversion<double>();

            modelBuilder.Entity<MealCycle>()
                .Property(m => m.OfficeSubsidyPercentage)
                .HasConversion<double>();

            modelBuilder.Entity<MealCycle>()
                .Property(m => m.KhalaBill)
                .HasConversion<double>();

            modelBuilder.Entity<MemberPayment>()
                .Property(p => p.Amount)
                .HasConversion<double>();

            modelBuilder.Entity<User>()
                .Property(u => u.WalletBalance)
                .HasConversion<double>();
        }
    }
}
