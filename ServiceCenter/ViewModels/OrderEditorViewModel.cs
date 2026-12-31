using System.Collections.ObjectModel;
using System.Windows;
using ServiceCenter.Models;
using ServiceCenter.Services;
using ServiceCenter.Views;

namespace ServiceCenter.ViewModels;

public class OrderEditorViewModel : ViewModelBase
{
    private readonly User _user;
    private readonly int? _orderId;
    public bool IsNew => _orderId == null;

    public ObservableCollection<string> DeviceTypes { get; } = new();
    public ObservableCollection<ServiceItem> Services { get; } = new();
    public ObservableCollection<SparePart> SpareParts { get; } = new();
    public ObservableCollection<OrderItemInput> Items { get; } = new();

    // === ДАННЫЕ КЛИЕНТА (ручной ввод) ===
    private string _clientFullName = "";
    public string ClientFullName { get => _clientFullName; set => SetProperty(ref _clientFullName, value); }

    private string _clientPhone = "";
    public string ClientPhone { get => _clientPhone; set => SetProperty(ref _clientPhone, value); }

    // === ДАННЫЕ ЗАКАЗА ===
    private DateTime _date = DateTime.Today;
    public DateTime Date { get => _date; set => SetProperty(ref _date, value); }

    private string _deviceType = "";
    public string DeviceType { get => _deviceType; set => SetProperty(ref _deviceType, value); }

    private string _deviceModel = "";
    public string DeviceModel { get => _deviceModel; set => SetProperty(ref _deviceModel, value); }

    private string? _serialNumber;
    public string? SerialNumber { get => _serialNumber; set => SetProperty(ref _serialNumber, value); }

    private string _defect = "";
    public string Defect { get => _defect; set => SetProperty(ref _defect, value); }

    private string? _complectation;
    public string? Complectation { get => _complectation; set => SetProperty(ref _complectation, value); }

    private int _warrantyMonths = 3;
    public int WarrantyMonths { get => _warrantyMonths; set => SetProperty(ref _warrantyMonths, value); }

    private ServiceItem? _selectedService;
    public ServiceItem? SelectedService { get => _selectedService; set => SetProperty(ref _selectedService, value); }

    private SparePart? _selectedSparePart;
    public SparePart? SelectedSparePart { get => _selectedSparePart; set => SetProperty(ref _selectedSparePart, value); }

    public decimal TotalSum => Items.Sum(i => i.Quantity * i.Price);

    public RelayCommand AddServiceCommand { get; }
    public RelayCommand AddPartCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public Action<bool>? CloseRequested;

    public OrderEditorViewModel(User user, int? orderId)
    {
        _user = user;
        _orderId = orderId;
        LoadReferenceData();
        if (orderId.HasValue) LoadOrder(orderId.Value);

        AddServiceCommand = new RelayCommand(AddServiceLine);
        AddPartCommand = new RelayCommand(AddPartLine);
        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
    }

    private void LoadReferenceData()
    {
        using var db = new Data.AppDbContext();

        DeviceTypes.Clear();
        DeviceTypes.Add("Ноутбук");
        DeviceTypes.Add("Смартфон");
        DeviceTypes.Add("Планшет");
        DeviceTypes.Add("ПК (стационарный)");
        DeviceTypes.Add("Монитор");
        DeviceTypes.Add("Принтер/МФУ");

        Services.Clear();
        foreach (var s in db.Services.Where(s => s.IsActive).OrderBy(s => s.Name))
            Services.Add(s);

        SpareParts.Clear();
        foreach (var p in db.SpareParts.Where(p => p.IsActive).OrderBy(p => p.Name))
            SpareParts.Add(p);
    }

    private void LoadOrder(int id)
    {
        var order = RepairOrderService.GetById(id);
        Date = order.Date;
        DeviceType = order.DeviceType;
        DeviceModel = order.DeviceModel;
        SerialNumber = order.SerialNumber;
        Defect = order.Defect;
        Complectation = order.Complectation;
        WarrantyMonths = order.WarrantyMonths;

        // Заполняем данные клиента из заказа
        if (order.Client != null)
        {
            ClientFullName = order.Client.FullName;
            ClientPhone = order.Client.Phone;
        }

        Items.Clear();
        foreach (var item in order.Items)
        {
            Items.Add(new OrderItemInput
            {
                ItemType = item.ItemType,
                ItemId = item.ItemId,
                Description = item.Description ?? "",
                Quantity = item.Quantity,
                Price = item.Price
            });
        }
        OnPropertyChanged(nameof(TotalSum));
    }

    private void AddServiceLine()
    {
        if (SelectedService == null)
        {
            MessageBox.Show("Сначала выберите услугу из списка.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Items.Add(new OrderItemInput
        {
            ItemType = LineKinds.Service,
            ItemId = SelectedService.Id,
            Description = SelectedService.Name,
            Quantity = 1,
            Price = SelectedService.Price
        });
        SelectedService = null;
        OnPropertyChanged(nameof(TotalSum));
    }

    private void AddPartLine()
    {
        if (SelectedSparePart == null)
        {
            MessageBox.Show("Сначала выберите запчасть из списка.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Items.Add(new OrderItemInput
        {
            ItemType = LineKinds.Part,
            ItemId = SelectedSparePart.Id,
            Description = SelectedSparePart.Name,
            Quantity = 1,
            Price = SelectedSparePart.Price
        });
        SelectedSparePart = null;
        OnPropertyChanged(nameof(TotalSum));
    }
    private void Save()
    {
        // Валидация
        if (string.IsNullOrWhiteSpace(ClientFullName))
        { MessageBox.Show("Введите ФИО клиента."); return; }
        if (string.IsNullOrWhiteSpace(ClientPhone))
        { MessageBox.Show("Введите телефон клиента."); return; }
        if (string.IsNullOrWhiteSpace(DeviceType))
        { MessageBox.Show("Выберите тип устройства."); return; }
        if (string.IsNullOrWhiteSpace(DeviceModel))
        { MessageBox.Show("Введите модель устройства."); return; }
        if (string.IsNullOrWhiteSpace(Defect))
        { MessageBox.Show("Опишите неисправность."); return; }
        if (Items.Count == 0)
        { MessageBox.Show("Добавьте хотя бы одну работу или запчасть."); return; }

        // Ищем клиента по телефону (ТЗ п. 4.2.1.2)
        int clientId;
        using (var db = new Data.AppDbContext())
        {
            var existing = db.Clients.FirstOrDefault(c => c.Phone == ClientPhone.Trim());
            if (existing != null)
            {
                clientId = existing.Id;
                // Если ФИО изменилось — обновляем
                if (existing.FullName != ClientFullName.Trim())
                {
                    existing.FullName = ClientFullName.Trim();
                    db.SaveChanges();
                }
            }
            else
            {
                var newClient = new Client
                {
                    FullName = ClientFullName.Trim(),
                    Phone = ClientPhone.Trim(),
                    IsActive = true
                };
                db.Clients.Add(newClient);
                db.SaveChanges();
                clientId = newClient.Id;
            }
        }

        var input = new OrderInput
        {
            Id = _orderId ?? 0,
            Date = Date,
            DeviceType = DeviceType,
            DeviceModel = DeviceModel,
            SerialNumber = SerialNumber,
            Defect = Defect,
            Complectation = Complectation,
            ClientId = clientId,
            WarrantyMonths = WarrantyMonths,
            Items = Items.ToList()
        };

        try
        {
            if (IsNew)
                RepairOrderService.Create(input, _user);
            else
                RepairOrderService.Update(input, _user);
            CloseRequested?.Invoke(true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}