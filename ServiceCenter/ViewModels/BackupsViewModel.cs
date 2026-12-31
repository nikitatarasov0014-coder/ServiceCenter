using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using ServiceCenter.Models;
using ServiceCenter.Services;

namespace ServiceCenter.ViewModels;

public class BackupsViewModel : ViewModelBase, IRefreshable
{
    private readonly User _user;
    public ObservableCollection<BackupInfo> Backups { get; } = new();

    private BackupInfo? _selectedBackup;
    public BackupInfo? SelectedBackup
    {
        get => _selectedBackup;
        set
        {
            if (SetProperty(ref _selectedBackup, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public RelayCommand CreateBackupCommand { get; }
    public RelayCommand DeleteBackupCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public BackupsViewModel(User user)
    {
        _user = user;
        Refresh();
        CreateBackupCommand = new RelayCommand(CreateBackup);
        DeleteBackupCommand = new RelayCommand(DeleteBackup);
        RefreshCommand = new RelayCommand(Refresh);
    }

    public void Refresh()
    {
        Backups.Clear();
        var list = BackupService.GetBackups();
        foreach (var b in list) Backups.Add(b);
    }

    private void CreateBackup()
    {
        try
        {
            BackupService.CreateBackup();
            MessageBox.Show("Резервная копия создана успешно.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            Refresh();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void DeleteBackup()
    {
        if (SelectedBackup == null)
        {
            MessageBox.Show("Выберите файл резервной копии в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (MessageBox.Show($"Удалить файл «{SelectedBackup.FileName}»?", "Подтверждение",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

        try
        {
            if (File.Exists(SelectedBackup.FullPath))
            {
                File.Delete(SelectedBackup.FullPath);
                AuditService.Log(_user, "Удаление резервной копии", SelectedBackup.FileName, "OK");
                Refresh();
            }
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}