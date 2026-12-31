using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using ServiceCenter.Models;
using ServiceCenter.Services;
using ServiceCenter.Views;

namespace ServiceCenter.ViewModels;

public class OrdersViewModel : ViewModelBase, IRefreshable
{
    private readonly User _user;
    public ObservableCollection<OrderListItem> Orders { get; } = new();
    public ObservableCollection<string> Statuses { get; } = new();
    public ObservableCollection<Client> Clients { get; } = new();

    private string? _selectedStatus;
    public string? SelectedStatus
    {
        get => _selectedStatus;
        set { if (SetProperty(ref _selectedStatus, value)) ApplyFilter(); }
    }

    private int? _selectedClientId;
    public int? SelectedClientId
    {
        get => _selectedClientId;
        set { if (SetProperty(ref _selectedClientId, value)) ApplyFilter(); }
    }

    private DateTime? _dateFrom;
    public DateTime? DateFrom
    {
        get => _dateFrom;
        set { if (SetProperty(ref _dateFrom, value)) ApplyFilter(); }
    }

    private DateTime? _dateTo;
    public DateTime? DateTo
    {
        get => _dateTo;
        set { if (SetProperty(ref _dateTo, value)) ApplyFilter(); }
    }

    private string? _searchText;
    public string? SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) ApplyFilter(); }
    }

    private OrderListItem? _selectedOrder;
    public OrderListItem? SelectedOrder
    {
        get => _selectedOrder;
        set
        {
            if (SetProperty(ref _selectedOrder, value))
            {
                // Ключевое исправление: сообщаем WPF, что нужно перепроверить CanExecute
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public RelayCommand CreateCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand CancelCommand { get; }
    public RelayCommand ChangeStatusCommand { get; }
    public RelayCommand PrintReceiptCommand { get; }
    public RelayCommand PrintActCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public OrdersViewModel(User user)
    {
        _user = user;
        LoadFilterData();
        Refresh();

        // Все команды БЕЗ CanExecute — проверка внутри метода
        CreateCommand = new RelayCommand(() => OpenEditor(null));
        EditCommand = new RelayCommand(EditOrder);
        CancelCommand = new RelayCommand(CancelOrder);
        ChangeStatusCommand = new RelayCommand(ChangeStatus);
        PrintReceiptCommand = new RelayCommand(PrintReceipt);
        PrintActCommand = new RelayCommand(PrintAct);
        RefreshCommand = new RelayCommand(Refresh);
    }

    public void Refresh()
    {
        Orders.Clear();
        var list = RepairOrderService.GetList(SelectedStatus, SelectedClientId, DateFrom, DateTo, SearchText);
        foreach (var o in list) Orders.Add(o);
    }

    private void ApplyFilter() => Refresh();

    private void LoadFilterData()
    {
        Statuses.Clear();
        Statuses.Add(null);
        Statuses.Add(OrderStatuses.Diagnosis);
        Statuses.Add(OrderStatuses.Waiting);
        Statuses.Add(OrderStatuses.InWork);
        Statuses.Add(OrderStatuses.WaitingParts);
        Statuses.Add(OrderStatuses.Ready);
        Statuses.Add(OrderStatuses.Closed);

        Clients.Clear();
        Clients.Add(new Client { Id = 0, FullName = "(все клиенты)" });
        using var db = new Data.AppDbContext();
        foreach (var c in db.Clients.Where(c => c.IsActive).OrderBy(c => c.FullName))
            Clients.Add(c);
    }

    private void OpenEditor(OrderListItem? order)
    {
        var editor = new OrderEditorViewModel(_user, order?.Id);
        var win = new OrderEditorWindow { DataContext = editor };
        if (win.ShowDialog() == true) Refresh();
    }

    private void EditOrder()
    {
        if (SelectedOrder == null)
        {
            MessageBox.Show("Выберите заказ в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        OpenEditor(SelectedOrder);
    }

    private void CancelOrder()
    {
        if (SelectedOrder == null)
        {
            MessageBox.Show("Выберите заказ в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show($"Отменить заказ {SelectedOrder.Number}?\nЗапчасти будут возвращены на склад.",
            "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            RepairOrderService.Cancel(SelectedOrder.Id, _user);
            Refresh();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void ChangeStatus()
    {
        if (SelectedOrder == null)
        {
            MessageBox.Show("Выберите заказ в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var win = new ChangeStatusWindow(SelectedOrder.Id);
        if (win.ShowDialog() != true) return;
        Refresh();
    }

    private void PrintReceipt()
    {
        if (SelectedOrder == null)
        {
            MessageBox.Show("Выберите заказ в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            var order = RepairOrderService.GetById(SelectedOrder.Id);
            var path = ExportService.ExportReceiptPdf(order);
            ExportService.Open(path);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void PrintAct()
    {
        if (SelectedOrder == null)
        {
            MessageBox.Show("Выберите заказ в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        try
        {
            var order = RepairOrderService.GetById(SelectedOrder.Id);
            var path = ExportService.ExportActPdf(order);
            ExportService.Open(path);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}