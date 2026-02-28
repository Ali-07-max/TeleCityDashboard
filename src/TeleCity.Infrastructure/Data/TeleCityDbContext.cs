using Microsoft.EntityFrameworkCore;
using TeleCity.Domain.Entities;

namespace TeleCity.Infrastructure.Data;

public class TeleCityDbContext : DbContext
{
    public TeleCityDbContext(DbContextOptions<TeleCityDbContext> options) : base(options) { }

    public DbSet<User>            Users            => Set<User>();
    public DbSet<DailyRecord>     DailyRecords     => Set<DailyRecord>();
    public DbSet<Debtor>          Debtors          => Set<Debtor>();
    public DbSet<DebtAccount>     DebtAccounts     => Set<DebtAccount>();
    public DbSet<DebtTransaction> DebtTransactions => Set<DebtTransaction>();
    public DbSet<FundAccount>     FundAccounts     => Set<FundAccount>();
    public DbSet<FundTransaction> FundTransactions => Set<FundTransaction>();
    public DbSet<AuditLog>        AuditLogs        => Set<AuditLog>();
    public DbSet<AppSetting>      AppSettings      => Set<AppSetting>();
    public DbSet<Company>         Companies        => Set<Company>();
    public DbSet<DailyRecordCompanyBalance> DailyRecordCompanyBalances => Set<DailyRecordCompanyBalance>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);

        // ── Users ──────────────────────────────────────────────────────────
        m.Entity<User>(e =>
        {
            e.HasKey(x => x.UserId);
            e.HasIndex(x => x.Username).IsUnique();
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(512).IsRequired();
        });

        // ── DailyRecords ───────────────────────────────────────────────────
        m.Entity<DailyRecord>(e =>
        {
            e.HasKey(x => x.DailyRecordId);
            e.HasIndex(x => new { x.Date, x.Status });
            e.Property(x => x.SchuldnerInfo).HasMaxLength(1000).HasDefaultValue(string.Empty);
            e.Property(x => x.Date).HasColumnType("TEXT"); // Store as ISO string in SQLite
            e.Property(x => x.DifferenceCents).HasDefaultValue(0);
        });

        // ── Debtors ────────────────────────────────────────────────────────
        m.Entity<Debtor>(e =>
        {
            e.HasKey(x => x.DebtorId);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.ContactInfo).HasMaxLength(500);
        });

        // ── DebtAccounts ───────────────────────────────────────────────────
        m.Entity<DebtAccount>(e =>
        {
            e.HasKey(x => x.DebtAccountId);
            e.HasIndex(x => x.DebtorId).IsUnique();  // One account per debtor

            e.HasOne(x => x.Debtor)
             .WithOne(d => d.Account)
             .HasForeignKey<DebtAccount>(x => x.DebtorId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(x => x.Transactions)
             .WithOne(t => t.Account)
             .HasForeignKey(t => t.DebtAccountId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── DebtTransactions ───────────────────────────────────────────────
        m.Entity<DebtTransaction>(e =>
        {
            e.HasKey(x => x.TxId);
            e.HasIndex(x => new { x.DebtorId, x.Date });
            e.Property(x => x.Note).HasMaxLength(500);

            e.HasOne(x => x.Debtor)
             .WithMany()
             .HasForeignKey(x => x.DebtorId)
             .OnDelete(DeleteBehavior.Restrict); // Keep debtor data
        });

        // ── FundAccounts ───────────────────────────────────────────────────
        m.Entity<FundAccount>(e =>
        {
            e.HasKey(x => x.FundAccountId);
            e.Property(x => x.PersonName).HasMaxLength(200).IsRequired();
            e.Property(x => x.ContactInfo).HasMaxLength(500);

            e.HasMany(x => x.Transactions)
             .WithOne(t => t.Account)
             .HasForeignKey(t => t.FundAccountId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── FundTransactions ───────────────────────────────────────────────
        m.Entity<FundTransaction>(e =>
        {
            e.HasKey(x => x.TxId);
            e.HasIndex(x => new { x.FundAccountId, x.Date });
            e.Property(x => x.Note).HasMaxLength(500);
        });

        // ── AuditLogs ──────────────────────────────────────────────────────
        m.Entity<AuditLog>(e =>
        {
            e.HasKey(x => x.LogId);
            e.HasIndex(x => x.CreatedAtUtc);
            e.HasIndex(x => x.UserId);
            e.Property(x => x.Role).HasMaxLength(50);
            e.Property(x => x.DeviceName).HasMaxLength(200);
            e.Property(x => x.EntityType).HasMaxLength(100).IsRequired();
            e.Property(x => x.EntityId).HasMaxLength(100);

            e.HasOne(x => x.User)
             .WithMany(u => u.AuditLogs)
             .HasForeignKey(x => x.UserId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── AppSettings ────────────────────────────────────────────────────
        m.Entity<AppSetting>(e =>
        {
            e.HasKey(x => x.AppSettingId);
            e.HasIndex(x => x.Key).IsUnique();
            e.Property(x => x.Key).HasMaxLength(100).IsRequired();
            e.Property(x => x.Value).HasMaxLength(2000).HasDefaultValue(string.Empty);
        });

        // ── Companies ─────────────────────────────────────────────────────
        m.Entity<Company>(e =>
        {
            e.HasKey(x => x.CompanyId);
            e.HasIndex(x => x.Name);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Type).HasConversion<string>();
        });

        // ── DailyRecordCompanyBalances ────────────────────────────────────
        m.Entity<DailyRecordCompanyBalance>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).ValueGeneratedOnAdd();
            e.HasIndex(x => new { x.DailyRecordId, x.CompanyId });
            
            e.HasOne(x => x.DailyRecord)
             .WithMany(d => d.CompanyBalances)
             .HasForeignKey(x => x.DailyRecordId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Company)
             .WithMany()
             .HasForeignKey(x => x.CompanyId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
