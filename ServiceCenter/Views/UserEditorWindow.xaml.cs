using System.Windows;
using ServiceCenter.ViewModels;

namespace ServiceCenter.Views;

public partial class UserEditorWindow : Window
{
    public UserEditorWindow()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            if (DataContext is UserEditorViewModel vm)
            {
                vm.CloseRequested += (ok) => { DialogResult = ok; Close(); };
            }
        };
    }
}