using System.Windows;
using ServiceCenter.Models;
using ServiceCenter.Services;

namespace ServiceCenter.Views;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        var login = LoginBox.Text.Trim();
        var password = PasswordBox.Password;

        var user = AuthService.Authenticate(login, password, out string error);
        if (user == null)
        {
            ErrorText.Text = error;
            return;
        }

        Session.CurrentUser = user;
        App.ShowMain(user);
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }
}