# Daily Records Company Cards Implementation Plan

## 1. Problem Analysis

**Current Issue:** Transactions/entries made via Quick Entry appear in Audit Log but NOT in Daily Records.

**Root Cause Analysis:**

Based on code review:

1. **QuickEntryViewModel.cs** - Has proper CompanyInputs collection and BuildRecord() correctly adds CompanyBalances:
   
```
csharp
   foreach (var input in CompanyInputs)
   {
       if (input.IncomeCents != 0 || input.ExpenseCents != 0)
       {
           record.CompanyBalances.Add(new DailyRecordCompanyBalance
           {
               CompanyId = input.CompanyId,
               IncomeCents = input.IncomeCents,
               ExpenseCents = input.ExpenseCents
           });
       }
   }
   
```

2. **DailyRecordService.cs** - SaveRecordAsync correctly processes CompanyBalances with navigation property

3. **DailyRecordsViewModel.cs** - Has DailyRecordRow class that builds CompanyBalanceList for display

4. **DailyRecordsView.xaml.cs** - Has GenerateDynamicColumns() to create UI columns dynamically

5. **ExcelExportService.cs** - Has proper export logic for company columns

**Potential Issues Found:**

1. **In DailyRecordRow constructor** - The CompanyBalanceList indexing might be wrong:
   
```
csharp
   CompanyBalanceList = new List<CompanyBalanceData>();
   if (r.CompanyBalances != null)
   {
       foreach (var company in activeCompanies)
       {
           var balance = r.CompanyBalances.FirstOrDefault(b => b.CompanyId == company.CompanyId);
           // ...
           CompanyBalanceList.Add(data);
           CompanyBalances[company.CompanyId] = data;
       }
   }
   
```
   This creates a list ordered by activeCompanies, but when binding in XAML with index, it expects the same order.

2. **Column Generation in DailyRecordsView.xaml.cs** - The column generation uses:
   
```
csharp
   $"CompanyBalanceList[{i}].Income"
   
```
   This assumes the list index matches the company index, which should work if both are ordered correctly.

3. **Missing null check** - In DailyRecordService, if CompanyBalances is null when loading, it won't crash but won't show data either.

---

## 2. Implementation Plan

### Phase 1: Add Debug Logging & Validation

1.1 **Add logging in DailyRecordsViewModel.LoadRecordsAsync()**
   - Log the count of loaded records and their CompanyBalances
   - Log ActiveCompanies count being loaded

1.2 **Add logging in DailyRecordService.GetByMonthAsync()**
   - Log the CompanyBalances count for each record

### Phase 2: Fix Data Loading Issues

2.1 **Ensure CompanyBalances are always initialized in DailyRecord entity**
   - Add null-coalescing in DailyRecord constructor

2.2 **Fix DailyRecordRow to handle null CompanyBalances properly**
   - Ensure the list indexing works correctly

### Phase 3: Improve UI - Add Company Cards to Daily Records

3.1 **Add Cards/Accordion for each company in DailyRecordsView.xaml**
   - Create a collapsible card for each company showing their daily totals
   - Show income, expense, and net balance per company

3.2 **Add company summary in the column headers or separate section**
   - Show company-wise totals for the month

### Phase 4: Enhance Excel Export

4.1 **Verify Excel export includes all company data**
   - Test that dynamic columns are created and populated correctly

4.2 **Add company-wise summary sheet in Excel**

### Phase 5: Additional Features

5.1 **Add filtering by company in Daily Records view**
5.2 **Add company-specific totals row**

---

## 3. Files to Modify

| File | Changes |
|------|---------|
| `DailyRecordsViewModel.cs` | Add debug logging, fix null handling |
| `DailyRecordService.cs` | Add logging for CompanyBalances |
| `DailyRecordsView.xaml` | Add company cards/accordion UI |
| `DailyRecordsView.xaml.cs` | Improve column generation, add card generation |
| `ExcelExportService.cs` | Add company summary sheet (if needed) |

---

## 4. Dependencies

- No new NuGet packages required
- Uses existing infrastructure (ClosedXML, EF Core)

---

## 5. Testing Checklist

- [ ] Create entry via Quick Entry with company data
- [ ] Verify entry appears in Daily Records view
- [ ] Verify company columns show correct values
- [ ] Verify Excel export includes company data
- [ ] Verify multiple companies display correctly

---

## 6. Follow-up Actions

1. Add debug logging to trace data flow
2. Test with actual data to reproduce issue
3. Implement company card UI improvements
4. Validate Excel export functionality
