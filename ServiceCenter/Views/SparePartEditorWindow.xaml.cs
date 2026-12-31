using System.Windows;
using ServiceCenter.ViewModels;

namespace ServiceCenter.Views;

public partial class SparePartEditorWindow : Window
{
    public SparePartEditorWindow()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            if (DataContext is SparePartEditorViewModel vm)
            {
                vm.CloseRequested += (ok) => { DialogResult = ok; Close(); };
            }
        };
    }
}