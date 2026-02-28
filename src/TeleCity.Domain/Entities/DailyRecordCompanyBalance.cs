using TeleCity.Domain.Enums;

namespace TeleCity.Domain.Entities;

public class DailyRecordCompanyBalance
{
    public int Id { get; set; }
    public int DailyRecordId { get; set; }
    public int CompanyId { get; set; }
    public long IncomeCents { get; set; }
    public long ExpenseCents { get; set; }
    
    public DailyRecord DailyRecord { get; set; } = null!;
    public Company Company { get; set; } = null!;
}
