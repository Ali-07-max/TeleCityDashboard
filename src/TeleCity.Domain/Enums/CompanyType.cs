namespace TeleCity.Domain.Enums;

public enum CompanyType
{
    IncomeOnly,    // Demcom +, ATG +
    ExpenseOnly,   // Demcom -, ATG -
    Both,          // Western Union, MoneyGram, RIA (can be positive or negative)
    Other          // Sonstige, Telfaz
}
