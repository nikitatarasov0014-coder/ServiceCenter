using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using ServiceCenter.Models;
using ServiceCenter.Services;
using ServiceCenter.Views;

namespace ServiceCenter.ViewModels;

public class SparePartsViewModel : ViewModelBase, IRefreshable
{
    private readonly User _user;
    public ObservableCollection<SparePart> Parts { get; } = new();

    private string? _searchText;
    public string? SearchText
    {
        get => _searchText;
        set { if (SetProperty(ref _searchText, value)) Refresh(); }
    }

    private SparePart? _selectedPart;
    public SparePart? SelectedPart
    {
        get => _selectedPart;
        set
        {
            if (SetProperty(ref _selectedPart, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public RelayCommand CreateCommand { get; }
    public RelayCommand EditCommand { get; }
    public RelayCommand DeleteCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public SparePartsViewModel(User user)
    {
        _user = user;
        Refresh();
        CreateCommand = new RelayCommand(() => OpenEditor(null));
        EditCommand = new RelayCommand(EditPart);
        DeleteCommand = new RelayCommand(DeletePart);
        RefreshCommand = new RelayCommand(Refresh);
    }

    public void Refresh()
    {
        Parts.Clear();
        using var db = new Data.AppDbContext();
        var q = db.SpareParts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(SearchText))
            q = q.Where(p => p.Name.Contains(SearchText) || p.Sku.Contains(SearchText));
        foreach (var p in q.Where(p => p.IsActive).OrderBy(p => p.Sku)) Parts.Add(p);
    }

    private void OpenEditor(SparePart? part)
    {
        var editor = new SparePartEditorViewModel(_user, part);
        var win = new SparePartEditorWindow { DataContext = editor };
        if (win.ShowDialog() == true) Refresh();
    }

    private void EditPart()
    {
        if (SelectedPart == null)
        {
            MessageBox.Show("Выберите запчасть в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        OpenEditor(SelectedPart);
    }

    private void DeletePart()
    {
        if (SelectedPart == null)
        {
            MessageBox.Show("Выберите запчасть в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show($"Удалить запчасть «{SelectedPart.Name}»?", "Подтверждение",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        using var db = new Data.AppDbContext();
        var p = db.SpareParts.Find(SelectedPart.Id);
        if (p != null) { p.IsActive = false; db.SaveChanges(); Refresh(); }
    }
}

public class SparePartEditorViewModel : ViewModelBase
{
    private readonly User _user;
    private readonly SparePart? _part;
    public bool IsNew => _part == null;

    private string _sku = "";
    public string Sku { get => _sku; set => SetProperty(ref _sku, value); }

    private string _name = "";
    public string Name { get => _name; set => SetProperty(ref _name, value); }

    private string? _category;
    public string? Category { get => _category; set => SetProperty(ref _category, value); }

    private decimal _price;
    public decimal Price { get => _price; set => SetProperty(ref _price, value); }

    private decimal _minStock;
    public decimal MinStock { get => _minStock; set => SetProperty(ref _minStock, value); }

    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public Action<bool>? CloseRequested;

    public SparePartEditorViewModel(User user, SparePart? part)
    {
        _user = user;
        _part = part;
        if (part != null)
        {
            Sku = part.Sku;
            Name = part.Name;
            Category = part.Category;
            Price = part.Price;
            MinStock = part.MinStock;
        }
        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(Sku))
        { MessageBox.Show("Введите артикул."); return; }
        if (string.IsNullOrWhiteSpace(Name))
        { MessageBox.Show("Введите наименование."); return; }

        using var db = new Data.AppDbContext();
        var p = _part ?? new SparePart();
        p.Sku = Sku.Trim().ToUpper();
        p.Name = Name.Trim();
        p.Category = string.IsNullOrWhiteSpace(Category) ? null : Category.Trim();
        p.Price = Price;
        p.MinStock = MinStock;
        p.IsActive = true;
        if (IsNew) db.SpareParts.Add(p);
        db.SaveChanges();
        CloseRequested?.Invoke(true);
    }
}