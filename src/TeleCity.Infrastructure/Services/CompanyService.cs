using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TeleCity.Application.Interfaces;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.Infrastructure.Data;

namespace TeleCity.Infrastructure.Services;

public class CompanyService : ICompanyService
{
    private readonly TeleCityDbContext _ctx;
    private readonly IAuditService _audit;
    private readonly ILogger<CompanyService> _logger;

    public CompanyService(TeleCityDbContext ctx, IAuditService audit, ILogger<CompanyService> logger)
    {
        _ctx = ctx;
        _audit = audit;
        _logger = logger;
    }

    public async Task<List<Company>> GetAllCompaniesAsync()
    {
        return await _ctx.Companies
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<List<Company>> GetActiveCompaniesAsync()
    {
        return await _ctx.Companies
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<Company> CreateCompanyAsync(string name, string displayName, CompanyType type, int displayOrder, int userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);

        // Check for duplicate name (case-insensitive)
        var existingCompany = await _ctx.Companies
            .FirstOrDefaultAsync(c => c.Name.ToLower() == name.Trim().ToLower());
        
        if (existingCompany != null)
        {
            throw new ArgumentException($"A company with the name '{name}' already exists.");
        }

        var company = new Company
        {
            Name = name.Trim(),
            DisplayName = displayName.Trim(),
            Type = type,
            IsActive = true,
            DisplayOrder = displayOrder,
            CreatedAt = DateTime.UtcNow
        };

        _ctx.Companies.Add(company);
        await _ctx.SaveChangesAsync();

        await _audit.LogAsync(userId, string.Empty, AuditActionType.SettingsChanged, nameof(Company),
            company.CompanyId.ToString(), null, null, new { name, displayName, type, displayOrder });

        _logger.LogInformation("Company created: {Name} by user {UserId}", name, userId);

        return company;
    }

    public async Task<Company> UpdateCompanyAsync(int companyId, string name, string displayName, 
        CompanyType type, bool isActive, int displayOrder, int userId)
    {
        var company = await _ctx.Companies.FindAsync(companyId)
            ?? throw new ArgumentException($"Company with ID {companyId} not found.");

        // Check for duplicate name (excluding current company)
        var duplicateCompany = await _ctx.Companies
            .FirstOrDefaultAsync(c => c.Name.ToLower() == name.Trim().ToLower() && c.CompanyId != companyId);
        
        if (duplicateCompany != null)
        {
            throw new ArgumentException($"A company with the name '{name}' already exists.");
        }

        var before = new { company.Name, company.DisplayName, company.Type, company.IsActive, company.DisplayOrder };

        company.Name = name.Trim();
        company.DisplayName = displayName.Trim();
        company.Type = type;
        company.IsActive = isActive;
        company.DisplayOrder = displayOrder;

        await _ctx.SaveChangesAsync();

        await _audit.LogAsync(userId, string.Empty, AuditActionType.SettingsChanged, nameof(Company),
            company.CompanyId.ToString(), null, before, new { name, displayName, type, isActive, displayOrder });

        _logger.LogInformation("Company updated: {Name} by user {UserId}", name, userId);

        return company;
    }

    public async Task DeleteCompanyAsync(int companyId, int userId)
    {
        var company = await _ctx.Companies.FindAsync(companyId)
            ?? throw new ArgumentException($"Company with ID {companyId} not found.");

        // Soft delete: set IsActive to false instead of removing
        var before = new { company.Name, company.DisplayName, company.IsActive };
        company.IsActive = false;
        await _ctx.SaveChangesAsync();

        await _audit.LogAsync(userId, string.Empty, AuditActionType.SettingsChanged, nameof(Company),
            companyId.ToString(), null, before, new { Name = company.Name, DisplayName = company.DisplayName, IsActive = false });

        _logger.LogInformation("Company soft deleted: {Name} by user {UserId}", company.Name, userId);
    }

    public async Task MoveCompanyUpAsync(int companyId, int userId)
    {
        var company = await _ctx.Companies.FindAsync(companyId)
            ?? throw new ArgumentException($"Company with ID {companyId} not found.");

        // Find the company with the next lower display order
        var previousCompany = await _ctx.Companies
            .Where(c => c.DisplayOrder < company.DisplayOrder)
            .OrderByDescending(c => c.DisplayOrder)
            .FirstOrDefaultAsync();

        if (previousCompany == null) return; // Already at top

        // Swap display orders
        var tempOrder = company.DisplayOrder;
        company.DisplayOrder = previousCompany.DisplayOrder;
        previousCompany.DisplayOrder = tempOrder;

        await _ctx.SaveChangesAsync();

        await _audit.LogAsync(userId, string.Empty, AuditActionType.SettingsChanged, nameof(Company),
            companyId.ToString(), null, null, new { Action = "MoveUp", MovedCompany = company.Name, SwappedWith = previousCompany.Name });

        _logger.LogInformation("Company moved up: {Name}", company.Name);
    }

    public async Task MoveCompanyDownAsync(int companyId, int userId)
    {
        var company = await _ctx.Companies.FindAsync(companyId)
            ?? throw new ArgumentException($"Company with ID {companyId} not found.");

        // Find the company with the next higher display order
        var nextCompany = await _ctx.Companies
            .Where(c => c.DisplayOrder > company.DisplayOrder)
            .OrderBy(c => c.DisplayOrder)
            .FirstOrDefaultAsync();

        if (nextCompany == null) return; // Already at bottom

        // Swap display orders
        var tempOrder = company.DisplayOrder;
        company.DisplayOrder = nextCompany.DisplayOrder;
        nextCompany.DisplayOrder = tempOrder;

        await _ctx.SaveChangesAsync();

        await _audit.LogAsync(userId, string.Empty, AuditActionType.SettingsChanged, nameof(Company),
            companyId.ToString(), null, null, new { Action = "MoveDown", MovedCompany = company.Name, SwappedWith = nextCompany.Name });

        _logger.LogInformation("Company moved down: {Name}", company.Name);
    }
}
