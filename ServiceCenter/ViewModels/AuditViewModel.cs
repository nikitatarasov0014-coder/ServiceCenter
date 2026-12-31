using System.Collections.ObjectModel;
using System.Windows;
using ServiceCenter.Models;
using ServiceCenter.Services;

namespace ServiceCenter.ViewModels;

public class AuditViewModel : ViewModelBase, IRefreshable
{
    public ObservableCollection<AuditEntry> Entries { get; } = new();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand ExportCommand { get; }

    public AuditViewModel()
    {
        Refresh();
        RefreshCommand = new RelayCommand(Refresh);
        ExportCommand = new RelayCommand(Export);
    }

    public void Refresh()
    {
        Entries.Clear();
        var list = AuditService.GetEntries();
        foreach (var e in list) Entries.Add(e);
    }

    private void Export()
    {
        try
        {
            var path = ExportService.ExportAuditXlsx(Entries.ToList());
            ExportService.Open(path);
        }
        catch { }
    }
}