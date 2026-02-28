using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using TeleCity.Domain.Entities;
using TeleCity.Domain.Enums;
using TeleCity.WPF.ViewModels;

namespace TeleCity.WPF.Views;

public partial class DailyRecordsView : UserControl
{
    public DailyRecordsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is DailyRecordsViewModel vm)
        {
            vm.PropertyChanged += OnViewModelPropertyChanged;
            // Generate columns initially if data already loaded
            if (vm.ActiveCompanies?.Count > 0)
            {
                GenerateDynamicColumns(vm.ActiveCompanies);
            }
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DailyRecordsViewModel.ActiveCompanies))
        {
            if (DataContext is DailyRecordsViewModel vm && vm.ActiveCompanies?.Count > 0)
            {
                System.Diagnostics.Debug.WriteLine($"[DailyRecordsView] Generating dynamic columns for {vm.ActiveCompanies.Count} companies");
                GenerateDynamicColumns(vm.ActiveCompanies);
            }
        }
    }

    private void GenerateDynamicColumns(ObservableCollection<Company> companies)
    {
        // Find the DataGrid in the visual tree
        var dataGrid = FindVisualChild<DataGrid>(this);
        if (dataGrid == null) 
        {
            System.Diagnostics.Debug.WriteLine("[DailyRecordsView] DataGrid not found!");
            return;
        }
        
        System.Diagnostics.Debug.WriteLine($"[DailyRecordsView] DataGrid found, generating columns for {companies.Count} companies");
        
        // Find where to insert dynamic columns (after legacy columns, before TOTAL and Differenz)
        // Legacy columns: Date, Demcom+/-, ATG+/-, WesternUnion, MoneyGram, RIA, Sonstige, Telfaz, Ausgaben, Schulden, Schuldner, EC, KAASE
        // That's columns 0-14 (15 columns total)
        // Then TOTAL (15), Differenz (16)
        // We insert dynamic companies before TOTAL
        
        int insertIndex = 15; // After all legacy columns
        
        var companyList = companies.OrderBy(c => c.DisplayOrder).ToList();
        for (int i = 0; i < companyList.Count; i++)
        {
            var company = companyList[i];
            System.Diagnostics.Debug.WriteLine($"[DailyRecordsView] Adding column for company: {company.DisplayName}, Type: {company.Type}");
            
            if (company.Type == CompanyType.Both)
            {
                // Two columns: + and -
                var incomeCol = new DataGridTextColumn
                {
                    Header = company.DisplayName + " +",
                    Binding = new System.Windows.Data.Binding($"CompanyBalanceList[{i}].Income"),
                    Width = new DataGridLength(100)
                };
                dataGrid.Columns.Insert(insertIndex, incomeCol);
                insertIndex++;
                
                var expenseCol = new DataGridTextColumn
                {
                    Header = company.DisplayName + " -",
                    Binding = new System.Windows.Data.Binding($"CompanyBalanceList[{i}].Expense"),
                    Width = new DataGridLength(100)
                };
                dataGrid.Columns.Insert(insertIndex, expenseCol);
                insertIndex++;
            }
            else if (company.Type == CompanyType.IncomeOnly)
            {
                var col = new DataGridTextColumn
                {
                    Header = company.DisplayName + " +",
                    Binding = new System.Windows.Data.Binding($"CompanyBalanceList[{i}].Income"),
                    Width = new DataGridLength(100)
                };
                dataGrid.Columns.Insert(insertIndex, col);
                insertIndex++;
            }
            else if (company.Type == CompanyType.ExpenseOnly)
            {
                var col = new DataGridTextColumn
                {
                    Header = company.DisplayName + " -",
                    Binding = new System.Windows.Data.Binding($"CompanyBalanceList[{i}].Expense"),
                    Width = new DataGridLength(100)
                };
                dataGrid.Columns.Insert(insertIndex, col);
                insertIndex++;
            }
            else // Other
            {
                // Show as single column with net amount
                var col = new DataGridTextColumn
                {
                    Header = company.DisplayName,
                    Binding = new System.Windows.Data.Binding($"CompanyBalanceList[{i}].Income"),
                    Width = new DataGridLength(100)
                };
                dataGrid.Columns.Insert(insertIndex, col);
                insertIndex++;
            }
        }
        
        System.Diagnostics.Debug.WriteLine($"[DailyRecordsView] Added {insertIndex - 15} company columns");
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T typedChild)
            {
                return typedChild;
            }
            var result = FindVisualChild<T>(child);
            if (result != null)
            {
                return result;
            }
        }
        return null;
    }
}
