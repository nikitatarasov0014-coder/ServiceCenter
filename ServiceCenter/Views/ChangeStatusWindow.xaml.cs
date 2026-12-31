using System.Windows;
using ServiceCenter.Models;
using ServiceCenter.Services;

namespace ServiceCenter.Views;

public partial class ChangeStatusWindow : Window
{
    private readonly int _orderId;

    public ChangeStatusWindow(int orderId)
    {
        InitializeComponent();
        _orderId = orderId;

        var order = RepairOrderService.GetById(orderId);
        var transitions = GetAllowedTransitions(order.Status);

        StatusList.ItemsSource = transitions;
    }

    private List<StatusOption> GetAllowedTransitions(string currentStatus)
    {
        var map = new Dictionary<string, List<StatusOption>>
        {
            [OrderStatuses.Diagnosis] = new()
            {
                new StatusOption { Code = OrderStatuses.Waiting, Name = "Ожидает согласия" },
                new StatusOption { Code = OrderStatuses.InWork, Name = "В работе" }
            },
            [OrderStatuses.Waiting] = new()
            {
                new StatusOption { Code = OrderStatuses.InWork, Name = "В работе" }
            },
            [OrderStatuses.InWork] = new()
            {
                new StatusOption { Code = OrderStatuses.WaitingParts, Name = "Ожидает запчастей" },
                new StatusOption { Code = OrderStatuses.Ready, Name = "Готов к выдаче" }
            },
            [OrderStatuses.WaitingParts] = new()
            {
                new StatusOption { Code = OrderStatuses.InWork, Name = "В работе" }
            },
            [OrderStatuses.Ready] = new()
            {
                new StatusOption { Code = OrderStatuses.Closed, Name = "Закрыт/Выдан" }
            },
        };
        return map.TryGetValue(currentStatus, out var list) ? list : new();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (StatusList.SelectedItem is StatusOption option)
        {
            try
            {
                var user = Session.CurrentUser;
                if (user != null)
                {
                    RepairOrderService.ChangeStatus(_orderId, option.Code, user);
                    DialogResult = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        else
        {
            MessageBox.Show("Выберите статус из списка.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}

public class StatusOption
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public override string ToString() => Name;
}