using System.Collections.ObjectModel;
using ServiceCenter.Models;

namespace ServiceCenter.ViewModels;

public class NavItem
{
    public string Title { get; set; } = "";
    public object VM { get; set; } = null!;
    public override string ToString() => Title;
}

public class MainViewModel : ViewModelBase
{
    private readonly User _user;
    public ObservableCollection<NavItem> NavItems { get; } = new();
    public string UserName { get; }
    public string UserRole { get; }
    public string TodayText => DateTime.Now.ToString("dd.MM.yyyy");

    private NavItem? _selectedNavItem;
    public NavItem? SelectedNavItem
    {
        get => _selectedNavItem;
        set
        {
            if (SetProperty(ref _selectedNavItem, value))
            {
                if (value?.VM is IRefreshable r) r.Refresh();
                CurrentView = value?.VM;
            }
        }
    }

    private object? _currentView;
    public object? CurrentView
    {
        get => _currentView;
        private set => SetProperty(ref _currentView, value);
    }

    public RelayCommand LogoutCommand { get; }
    public Action? LogoutRequested;

    public MainViewModel(User user)
    {
        _user = user;
        UserName = user.FullName;
        UserRole = user.Role?.Name ?? "";

        Add("Заказы-наряды", new OrdersViewModel(user));
        Add("Остатки запчастей", new StockViewModel());

        if (user.Role?.Code == RoleCodes.Receiver || user.Role?.Code == RoleCodes.Admin)
        {
            Add("Клиенты", new ClientsViewModel(user));
        }

        if (user.Role?.Code == RoleCodes.Admin)
        {
            Add("Справочник услуг", new ServicesViewModel(user));
            Add("Справочник запчастей", new SparePartsViewModel(user));
            Add("Пользователи", new UsersViewModel(user));
            Add("Журнал операций", new AuditViewModel());
            Add("Резервные копии", new BackupsViewModel(user));
            Add("Отчёты", new ReportsViewModel());
        }

        LogoutCommand = new RelayCommand(() => LogoutRequested?.Invoke());
        SelectedNavItem = NavItems.FirstOrDefault();
    }

    private void Add(string title, object vm) =>
        NavItems.Add(new NavItem { Title = title, VM = vm });
}