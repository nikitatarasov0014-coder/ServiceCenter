using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using ServiceCenter.Models;
using ServiceCenter.Services;

namespace ServiceCenter.ViewModels;

public class ClientsViewModel : ViewModelBase, IRefreshable
{
    private readonly User _user;
    public ObservableCollection<Client> Clients { get; } = new();

    private string? _searchText;
    public string? SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) Refresh(); }
    }

    private Client? _selectedClient;
    public Client? SelectedClient
    {
        get => _selectedClient;
        set
        {
            if (SetProperty(ref _selectedClient, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public RelayCommand CreateCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand HistoryCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public ClientsViewModel(User user)
    {
        _user = user;
        Refresh();
        CreateCommand = new RelayCommand(CreateClient);
        DeleteCommand = new RelayCommand(DeleteClient);
        HistoryCommand = new RelayCommand(ShowHistory);
        RefreshCommand = new RelayCommand(Refresh);
    }

    public void Refresh()
    {
        Clients.Clear();
        using var db = new Data.AppDbContext();
        var q = db.Clients.AsQueryable();
        if (!string.IsNullOrWhiteSpace(SearchText))
            q = q.Where(c => c.FullName.Contains(SearchText) || c.Phone.Contains(SearchText));
        foreach (var c in q.Where(c => c.IsActive).OrderBy(c => c.FullName)) Clients.Add(c);
    }

    private void CreateClient()
    {
        var name = Microsoft.VisualBasic.Interaction.InputBox("ФИО клиента:", "Новый клиент", "");
        var phone = Microsoft.VisualBasic.Interaction.InputBox("Телефон:", "Новый клиент", "");
        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(phone))
        {
            using var db = new Data.AppDbContext();
            db.Clients.Add(new Client { FullName = name.Trim(), Phone = phone.Trim(), IsActive = true });
            db.SaveChanges();
            Refresh();
        }
    }

    private void DeleteClient()
    {
        if (SelectedClient == null)
        {
            MessageBox.Show("Выберите клиента в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show($"Удалить клиента «{SelectedClient.FullName}»?", "Подтверждение",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        using var db = new Data.AppDbContext();
        var c = db.Clients.Find(SelectedClient.Id);
        if (c != null) { c.IsActive = false; db.SaveChanges(); Refresh(); }
    }

    private void ShowHistory()
    {
        if (SelectedClient == null)
        {
            MessageBox.Show("Выберите клиента в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var history = RepairOrderService.GetClientHistory(SelectedClient.Id);
        if (history.Count == 0)
        {
            MessageBox.Show($"У клиента {SelectedClient.FullName} нет обращений.", "История",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var msg = $"История обращений клиента {SelectedClient.FullName} ({SelectedClient.Phone}):\n\n";
        foreach (var h in history)
        {
            msg += $"• {h.OrderNumber} от {h.DateText} — {h.DeviceInfo}\n";
            msg += $"  Дефект: {h.Defect}\n";
            msg += $"  Статус: {h.StatusName}, Сумма: {h.TotalSum:N2} руб.\n\n";
        }
        MessageBox.Show(msg, $"История обращений ({history.Count} заказ(ов))",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }
}