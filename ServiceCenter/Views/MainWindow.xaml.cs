using System.Windows;
using ServiceCenter.ViewModels;

namespace ServiceCenter.Views;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        DataContext = vm;
        vm.LogoutRequested += () =>
        {
            Close();
            App.Logout();
        };
    }
}