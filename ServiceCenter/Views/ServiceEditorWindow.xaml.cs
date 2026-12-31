using System.Windows;
using ServiceCenter.ViewModels;

namespace ServiceCenter.Views;

public partial class ServiceEditorWindow : Window
{
    public ServiceEditorWindow()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            if (DataContext is ServiceEditorViewModel vm)
            {
                vm.CloseRequested += (ok) => { DialogResult = ok; Close(); };
            }
        };
    }
}