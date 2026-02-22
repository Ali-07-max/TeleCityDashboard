using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeleCity.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppSettings",
                columns: table => new
                {
                    AppSettingId = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    Key   = table.Column<string>(maxLength: 100, nullable: false),
                    Value = table.Column<string>(maxLength: 2000, nullable: false, defaultValue: "")
                },
                constraints: table => table.PrimaryKey("PK_AppSettings", x => x.AppSettingId));

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId       = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    Username     = table.Column<string>(maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(maxLength: 512, nullable: false),
                    Role         = table.Column<int>(nullable: false),
                    IsActive     = table.Column<bool>(nullable: false, defaultValue: true),
                    CreatedAt    = table.Column<DateTime>(nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_Users", x => x.UserId));

            migrationBuilder.CreateTable(
                name: "DailyRecords",
                columns: table => new
                {
                    DailyRecordId      = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    Date               = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DemcomIncomeCents  = table.Column<long>(nullable: false, defaultValue: 0L),
                    DemcomExpenseCents = table.Column<long>(nullable: false, defaultValue: 0L),
                    ATGIncomeCents     = table.Column<long>(nullable: false, defaultValue: 0L),
                    ATGExpenseCents    = table.Column<long>(nullable: false, defaultValue: 0L),
                    WesternUnionCents  = table.Column<long>(nullable: false, defaultValue: 0L),
                    MoneyGramCents     = table.Column<long>(nullable: false, defaultValue: 0L),
                    RIACents           = table.Column<long>(nullable: false, defaultValue: 0L),
                    SonstigeCents      = table.Column<long>(nullable: false, defaultValue: 0L),
                    TelfazCents        = table.Column<long>(nullable: false, defaultValue: 0L),
                    AusgabenCents      = table.Column<long>(nullable: false, defaultValue: 0L),
                    SchuldenCents      = table.Column<long>(nullable: false, defaultValue: 0L),
                    SchuldnerInfo      = table.Column<string>(maxLength: 1000, nullable: false, defaultValue: ""),
                    EcPaymentsCents    = table.Column<long>(nullable: false, defaultValue: 0L),
                    KaaseCents         = table.Column<long>(nullable: false, defaultValue: 0L),
                    TotalCents         = table.Column<long>(nullable: false, defaultValue: 0L),
                    Status             = table.Column<int>(nullable: false, defaultValue: 0),
                    RevisionGroupId    = table.Column<Guid>(nullable: false),
                    CreatedBy          = table.Column<int>(nullable: false),
                    CreatedAt          = table.Column<DateTime>(nullable: false),
                    UpdatedBy          = table.Column<int>(nullable: true),
                    UpdatedAt          = table.Column<DateTime>(nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_DailyRecords", x => x.DailyRecordId));

            migrationBuilder.CreateTable(
                name: "Debtors",
                columns: table => new
                {
                    DebtorId    = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    Name        = table.Column<string>(maxLength: 200, nullable: false),
                    ContactInfo = table.Column<string>(maxLength: 500, nullable: true),
                    IsActive    = table.Column<bool>(nullable: false, defaultValue: true),
                    CreatedBy   = table.Column<int>(nullable: false),
                    CreatedAt   = table.Column<DateTime>(nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_Debtors", x => x.DebtorId));

            migrationBuilder.CreateTable(
                name: "DebtAccounts",
                columns: table => new
                {
                    DebtAccountId = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    DebtorId      = table.Column<int>(nullable: false),
                    CreatedAt     = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DebtAccounts", x => x.DebtAccountId);
                    table.ForeignKey("FK_DebtAccounts_Debtors_DebtorId", x => x.DebtorId, "Debtors", "DebtorId", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DebtTransactions",
                columns: table => new
                {
                    TxId          = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    DebtorId      = table.Column<int>(nullable: false),
                    DebtAccountId = table.Column<int>(nullable: false),
                    Date          = table.Column<DateTime>(nullable: false),
                    Type          = table.Column<int>(nullable: false),
                    AmountCents   = table.Column<long>(nullable: false),
                    Note          = table.Column<string>(maxLength: 500, nullable: true),
                    CreatedBy     = table.Column<int>(nullable: false),
                    CreatedAt     = table.Column<DateTime>(nullable: false),
                    ReferenceTxId = table.Column<int>(nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DebtTransactions", x => x.TxId);
                    table.ForeignKey("FK_DebtTransactions_DebtAccounts_DebtAccountId", x => x.DebtAccountId, "DebtAccounts", "DebtAccountId", onDelete: ReferentialAction.Cascade);
                    table.ForeignKey("FK_DebtTransactions_Debtors_DebtorId", x => x.DebtorId, "Debtors", "DebtorId", onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FundAccounts",
                columns: table => new
                {
                    FundAccountId = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    PersonName    = table.Column<string>(maxLength: 200, nullable: false),
                    ContactInfo   = table.Column<string>(maxLength: 500, nullable: true),
                    IsActive      = table.Column<bool>(nullable: false, defaultValue: true),
                    CreatedBy     = table.Column<int>(nullable: false),
                    CreatedAt     = table.Column<DateTime>(nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_FundAccounts", x => x.FundAccountId));

            migrationBuilder.CreateTable(
                name: "FundTransactions",
                columns: table => new
                {
                    TxId          = table.Column<int>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    FundAccountId = table.Column<int>(nullable: false),
                    Date          = table.Column<DateTime>(nullable: false),
                    Type          = table.Column<int>(nullable: false),
                    AmountCents   = table.Column<long>(nullable: false),
                    Note          = table.Column<string>(maxLength: 500, nullable: true),
                    CreatedBy     = table.Column<int>(nullable: false),
                    CreatedAt     = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FundTransactions", x => x.TxId);
                    table.ForeignKey("FK_FundTransactions_FundAccounts_FundAccountId", x => x.FundAccountId, "FundAccounts", "FundAccountId", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    LogId          = table.Column<long>(nullable: false).Annotation("Sqlite:Autoincrement", true),
                    UserId         = table.Column<int>(nullable: false),
                    Role           = table.Column<string>(maxLength: 50, nullable: false),
                    DeviceName     = table.Column<string>(maxLength: 200, nullable: false),
                    ActionType     = table.Column<int>(nullable: false),
                    EntityType     = table.Column<string>(maxLength: 100, nullable: false),
                    EntityId       = table.Column<string>(maxLength: 100, nullable: true),
                    AmountCents    = table.Column<long>(nullable: true),
                    BeforeJson     = table.Column<string>(nullable: true),
                    AfterJson      = table.Column<string>(nullable: true),
                    CreatedAtUtc   = table.Column<DateTime>(nullable: false),
                    CreatedAtLocal = table.Column<DateTime>(nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.LogId);
                    table.ForeignKey("FK_AuditLogs_Users_UserId", x => x.UserId, "Users", "UserId", onDelete: ReferentialAction.Restrict);
                });

            // Indexes
            migrationBuilder.CreateIndex("IX_AppSettings_Key",                "AppSettings",     "Key",                           unique: true);
            migrationBuilder.CreateIndex("IX_Users_Username",                 "Users",           "Username",                      unique: true);
            migrationBuilder.CreateIndex("IX_DailyRecords_Date_Status",       "DailyRecords",    new[] { "Date", "Status" });
            migrationBuilder.CreateIndex("IX_DebtAccounts_DebtorId",          "DebtAccounts",    "DebtorId",                      unique: true);
            migrationBuilder.CreateIndex("IX_DebtTransactions_DebtAccountId", "DebtTransactions","DebtAccountId");
            migrationBuilder.CreateIndex("IX_DebtTransactions_DebtorId_Date", "DebtTransactions",new[] { "DebtorId", "Date" });
            migrationBuilder.CreateIndex("IX_FundTransactions_FundAccountId", "FundTransactions","FundAccountId");
            migrationBuilder.CreateIndex("IX_AuditLogs_UserId",               "AuditLogs",       "UserId");
            migrationBuilder.CreateIndex("IX_AuditLogs_CreatedAtUtc",         "AuditLogs",       "CreatedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("AuditLogs");
            migrationBuilder.DropTable("DebtTransactions");
            migrationBuilder.DropTable("DebtAccounts");
            migrationBuilder.DropTable("Debtors");
            migrationBuilder.DropTable("FundTransactions");
            migrationBuilder.DropTable("FundAccounts");
            migrationBuilder.DropTable("DailyRecords");
            migrationBuilder.DropTable("AppSettings");
            migrationBuilder.DropTable("Users");
        }
    }
}
