using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using ServiceCenter.Models;
using ServiceCenter.Services;
using ServiceCenter.Views;

namespace ServiceCenter.ViewModels;

public class ServicesViewModel : ViewModelBase, IRefreshable
{
    private readonly User _user;
    public ObservableCollection<ServiceItem> Services { get; } = new();

    private string? _searchText;
    public string? SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) Refresh(); }
    }

    private ServiceItem? _selectedService;
    public ServiceItem? SelectedService
    {
        get => _selectedService;
        set
        {
            if (SetProperty(ref _selectedService, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public RelayCommand CreateCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public ServicesViewModel(User user)
    {
        _user = user;
        Refresh();
        CreateCommand = new RelayCommand(() => OpenEditor(null));
        EditCommand = new RelayCommand(EditService);
        DeleteCommand = new RelayCommand(DeleteService);
        RefreshCommand = new RelayCommand(Refresh);
    }

    public void Refresh()
    {
        Services.Clear();
        using var db = new Data.AppDbContext();
        var q = db.Services.AsQueryable();
        if (!string.IsNullOrWhiteSpace(SearchText))
            q = q.Where(s => s.Name.Contains(SearchText));
        foreach (var s in q.Where(s => s.IsActive).OrderBy(s => s.Name)) Services.Add(s);
    }

    private void OpenEditor(ServiceItem? service)
    {
        var editor = new ServiceEditorViewModel(_user, service);
        var win = new ServiceEditorWindow { DataContext = editor };
        if (win.ShowDialog() == true) Refresh();
    }

    private void EditService()
    {
        if (SelectedService == null)
        {
            MessageBox.Show("Выберите услугу в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        OpenEditor(SelectedService);
    }

    private void DeleteService()
    {
        if (SelectedService == null)
        {
            MessageBox.Show("Выберите услугу в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show($"Удалить услугу «{SelectedService.Name}»?", "Подтверждение",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        using var db = new Data.AppDbContext();
        var s = db.Services.Find(SelectedService.Id);
        if (s != null) { s.IsActive = false; db.SaveChanges(); Refresh(); }
    }
}

public class ServiceEditorViewModel : ViewModelBase
{
    private readonly User _user;
    private readonly ServiceItem? _service;
    public bool IsNew => _service == null;

    private string _name = "";
    public string Name { get => _name; set => SetProperty(ref _name, value); }

    private decimal _price;
    public decimal Price { get => _price; set => SetProperty(ref _price, value); }

    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public Action<bool>? CloseRequested;

    public ServiceEditorViewModel(User user, ServiceItem? service)
    {
        _user = user;
        _service = service;
        if (service != null)
        {
            Name = service.Name;
            Price = service.Price;
        }
        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(Name))
        { MessageBox.Show("Введите наименование услуги."); return; }

        using var db = new Data.AppDbContext();
        var s = _service ?? new ServiceItem();
        s.Name = Name.Trim();
        s.Price = Price;
        s.IsActive = true;
        if (IsNew) db.Services.Add(s);
        db.SaveChanges();
        CloseRequested?.Invoke(true);
    }
}