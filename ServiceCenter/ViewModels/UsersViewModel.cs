using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using ServiceCenter.Models;
using ServiceCenter.Services;
using ServiceCenter.Views;

namespace ServiceCenter.ViewModels;

public class UsersViewModel : ViewModelBase, IRefreshable
{
    private readonly User _user;
    public ObservableCollection<User> Users { get; } = new();

    private string? _searchText;
    public string? SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                Refresh();
            }
        }
    }

    private User? _selectedUser;
    public User? SelectedUser
    {
        get => _selectedUser;
        set
        {
            if (SetProperty(ref _selectedUser, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public RelayCommand CreateCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public UsersViewModel(User user)
    {
        _user = user;
        Refresh();
        CreateCommand = new RelayCommand(() => OpenEditor(null));
        EditCommand = new RelayCommand(EditUser);
        DeleteCommand = new RelayCommand(DeleteUser);
        RefreshCommand = new RelayCommand(Refresh);
    }

    public void Refresh()
    {
        Users.Clear();
        using var db = new Data.AppDbContext();
        var q = db.Users.Include(u => u.Role).AsQueryable();

        // Фильтрация по поиску (логин или ФИО)
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var search = SearchText.Trim().ToLower();
            q = q.Where(u => u.Login.ToLower().Contains(search) ||
                             u.FullName.ToLower().Contains(search));
        }

        foreach (var u in q.OrderBy(u => u.Login)) Users.Add(u);
    }

    private void OpenEditor(User? user)
    {
        var editor = new UserEditorViewModel(_user, user);
        var win = new UserEditorWindow { DataContext = editor };
        if (win.ShowDialog() == true) Refresh();
    }

    private void EditUser()
    {
        if (SelectedUser == null)
        {
            MessageBox.Show("Выберите пользователя в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        OpenEditor(SelectedUser);
    }

    private void DeleteUser()
    {
        if (SelectedUser == null)
        {
            MessageBox.Show("Выберите пользователя в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SelectedUser.Id == _user.Id)
        {
            MessageBox.Show("Нельзя удалить собственную учётную запись.", "Запрет",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        using (var dbCheck = new Data.AppDbContext())
        {
            var adminRole = dbCheck.Roles.FirstOrDefault(r => r.Code == RoleCodes.Admin);
            if (adminRole != null && SelectedUser.RoleId == adminRole.Id)
            {
                var adminCount = dbCheck.Users.Count(u => u.RoleId == adminRole.Id && u.IsActive);
                if (adminCount <= 1)
                {
                    MessageBox.Show("Нельзя удалить последнего активного администратора.", "Запрет",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }
        }

        if (MessageBox.Show(
            $"Деактивировать учётную запись «{SelectedUser.FullName}» ({SelectedUser.Login})?\n\n" +
            "Учётная запись будет отключена (пользователь не сможет войти),\n" +
            "но его данные и история заказов сохранятся в базе.",
            "Подтверждение удаления",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        try
        {
            using var db = new Data.AppDbContext();
            var u = db.Users.Find(SelectedUser.Id);
            if (u != null)
            {
                u.IsActive = false;
                db.SaveChanges();
                AuditService.Log(_user, "Удаление (деактивация) пользователя", u.Login, "OK");
                Refresh();
                MessageBox.Show("Учётная запись деактивирована.", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

public class UserEditorViewModel : ViewModelBase
{
    private readonly User _currentUser;
    private readonly User? _editingUser;
    public bool IsNew => _editingUser == null;

    public ObservableCollection<Role> Roles { get; } = new();

    private string _login = "";
    public string Login { get => _login; set => SetProperty(ref _login, value); }

    private string _fullName = "";
    public string FullName { get => _fullName; set => SetProperty(ref _fullName, value); }

    private string _password = "";
    public string Password { get => _password; set => SetProperty(ref _password, value); }

    private Role? _selectedRole;
    public Role? SelectedRole { get => _selectedRole; set => SetProperty(ref _selectedRole, value); }

    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public Action<bool>? CloseRequested;

    public UserEditorViewModel(User currentUser, User? editingUser)
    {
        _currentUser = currentUser;
        _editingUser = editingUser;

        using var db = new Data.AppDbContext();
        foreach (var r in db.Roles) Roles.Add(r);

        if (editingUser != null)
        {
            Login = editingUser.Login;
            FullName = editingUser.FullName;
            SelectedRole = Roles.FirstOrDefault(r => r.Id == editingUser.RoleId);
        }

        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(Login))
        { MessageBox.Show("Введите логин."); return; }
        if (Login.Length < 3)
        { MessageBox.Show("Логин должен быть не короче 3 символов."); return; }
        if (string.IsNullOrWhiteSpace(FullName))
        { MessageBox.Show("Введите ФИО."); return; }
        if (SelectedRole == null)
        { MessageBox.Show("Выберите роль."); return; }

        if (IsNew)
        {
            if (string.IsNullOrWhiteSpace(Password))
            { MessageBox.Show("Задайте пароль."); return; }
            if (Password.Length < 8)
            { MessageBox.Show("Пароль должен быть не менее 8 символов (ТЗ п.4.4.3)."); return; }
        }
        else if (!string.IsNullOrWhiteSpace(Password) && Password.Length < 8)
        {
            MessageBox.Show("Новый пароль должен быть не менее 8 символов (ТЗ п.4.4.3).");
            return;
        }

        using var db = new Data.AppDbContext();
        var user = _editingUser ?? new User();
        user.Login = Login.Trim().ToLowerInvariant();
        user.FullName = FullName.Trim();
        user.RoleId = SelectedRole.Id;
        user.IsActive = true;

        if (IsNew)
        {
            if (db.Users.Any(u => u.Login == user.Login))
            { MessageBox.Show("Такой логин уже занят."); return; }
            user.PasswordHash = PasswordHasher.Hash(Password);
            db.Users.Add(user);
        }
        else if (!string.IsNullOrWhiteSpace(Password))
        {
            user.PasswordHash = PasswordHasher.Hash(Password);
        }

        db.SaveChanges();
        AuditService.Log(_currentUser, IsNew ? "Создание пользователя" : "Изменение пользователя",
            user.Login, "OK");
        CloseRequested?.Invoke(true);
    }
}