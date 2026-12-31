using System.Collections.ObjectModel;
using System.Windows;
using ServiceCenter.Models;
using ServiceCenter.Services;

namespace ServiceCenter.ViewModels;

public class ReportsViewModel : ViewModelBase, IRefreshable
{
    public ObservableCollection<RevenueRow> Rows { get; } = new();

    private DateTime _dateFrom = DateTime.Today.AddMonths(-1);
    public DateTime DateFrom
    {
        get => _dateFrom;
        set { if (SetProperty(ref _dateFrom, value)) Refresh(); }
    }

    private DateTime _dateTo = DateTime.Today;
    public DateTime DateTo
    {
        get => _dateTo;
        set { if (SetProperty(ref _dateTo, value)) Refresh(); }
    }

    public decimal TotalOrders => Rows.Sum(r => r.OrderCount);
    public decimal TotalRevenue => Rows.Sum(r => r.Total);

    public RelayCommand RefreshCommand { get; }
    public RelayCommand ExportCommand { get; }

    public ReportsViewModel()
    {
        Refresh();
        RefreshCommand = new RelayCommand(Refresh);
        ExportCommand = new RelayCommand(Export);
    }

    public void Refresh()
    {
        Rows.Clear();
        var list = RepairOrderService.GetRevenueReport(DateFrom, DateTo);
        foreach (var r in list) Rows.Add(r);
        OnPropertyChanged(nameof(TotalOrders));
        OnPropertyChanged(nameof(TotalRevenue));
    }

    private void Export()
    {
        try
        {
            var path = ExportService.ExportRevenueXlsx(Rows.ToList(), DateFrom, DateTo);
            ExportService.Open(path);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}