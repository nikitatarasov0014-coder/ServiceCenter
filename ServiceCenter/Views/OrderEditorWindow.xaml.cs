using System.Windows;
using ServiceCenter.ViewModels;

namespace ServiceCenter.Views;

public partial class OrderEditorWindow : Window
{
    public OrderEditorWindow()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            if (DataContext is OrderEditorViewModel vm)
            {
                vm.CloseRequested += (ok) => { DialogResult = ok; Close(); };
            }
        };
    }
}