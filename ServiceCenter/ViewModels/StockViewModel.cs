using System.Collections.ObjectModel;
using System.Windows;
using ServiceCenter.Models;
using ServiceCenter.Services;

namespace ServiceCenter.ViewModels;

public class StockViewModel : ViewModelBase, IRefreshable
{
    public ObservableCollection<StockRow> Rows { get; } = new();

    private DateTime _reportDate = DateTime.Today;
    public DateTime ReportDate
    {
        get => _reportDate;
        set { if (SetProperty(ref _reportDate, value)) Refresh(); }
    }

    private bool _lowOnly;
    public bool LowOnly
    {
        get => _lowOnly;
        set { if (SetProperty(ref _lowOnly, value)) Refresh(); }
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand ExportPdfCommand { get; }
    public RelayCommand ExportXlsxCommand { get; }

    public StockViewModel()
    {
        Refresh();
        RefreshCommand = new RelayCommand(Refresh);
        ExportPdfCommand = new RelayCommand(ExportPdf);
        ExportXlsxCommand = new RelayCommand(ExportXlsx);
    }

    public void Refresh()
    {
        Rows.Clear();
        var rows = ReportService.GetStock(ReportDate, null, null, LowOnly);
        foreach (var r in rows) Rows.Add(r);
    }

    private void ExportPdf()
    {
        try
        {
            var path = ExportService.ExportStockPdf(Rows.ToList(), ReportDate, "Остатки запчастей");
            ExportService.Open(path);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void ExportXlsx()
    {
        try
        {
            var path = ExportService.ExportStockXlsx(Rows.ToList(), ReportDate, "Остатки запчастей");
            ExportService.Open(path);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}