using DocumentFormat.OpenXml.Spreadsheet;
using ServiceCenter.Services;
using ServiceCenter.ViewModels;
using ServiceCenter.Views;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using ServiceCenter.Models;

namespace ServiceCenter;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var ru = new CultureInfo("ru-RU");
        CultureInfo.DefaultThreadCurrentCulture = ru;
        CultureInfo.DefaultThreadCurrentUICulture = ru;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(ru.IetfLanguageTag)));

        DispatcherUnhandledException += OnDispatcherUnhandled;
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
                AuditService.LogError(ex, "Необработанная ошибка приложения");
        };

        try
        {
            AppPaths.EnsureDirectories();
            DbInitializer.Initialize();
            BackupService.EnsureDailyBackup();
        }
        catch (Exception ex)
        {
            AuditService.LogError(ex, "Запуск приложения");
            MessageBox.Show(
                "Не удалось запустить приложение.\n\n" + ex.Message,
                "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        ShowLogin();
    }

    public static void ShowLogin()
    {
        var login = new LoginWindow();
        Application.Current.MainWindow = login;
        login.Show();
    }

    public static void ShowMain(User user)
    {
        var main = new MainWindow(new MainViewModel(user));
        Application.Current.MainWindow = main;
        main.Show();
    }

    public static void Logout()
    {
        Session.CurrentUser = null;
        ShowLogin();
    }

    private void OnDispatcherUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        AuditService.LogError(e.Exception, "Ошибка интерфейса");
        MessageBox.Show("Произошла непредвиденная ошибка:\n\n" + e.Exception.Message,
            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}