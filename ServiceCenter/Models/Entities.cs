using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServiceCenter.Models;

public static class RoleCodes
{
    public const string Admin = "admin";
    public const string Receiver = "receiver";
    public const string Master = "master";
}

public static class OrderStatuses
{
    public const string Diagnosis = "diagnosis";
    public const string Waiting = "waiting";
    public const string InWork = "in_work";
    public const string WaitingParts = "waiting_parts";
    public const string Ready = "ready";
    public const string Closed = "closed";
}

public static class LineKinds
{
    public const string Service = "service";
    public const string Part = "spare_part";
}

public static class MoveTypes
{
    public const string Income = "income";
    public const string IssueToOrder = "issue_to_order";
    public const string Correction = "correction";
    public const string ReturnFromCancel = "return_from_cancel";
}

public static class DisplayHelper
{
    public static string StatusName(string? status) => status switch
    {
        OrderStatuses.Diagnosis => "Диагностика",
        OrderStatuses.Waiting => "Ожидает согласия",
        OrderStatuses.InWork => "В работе",
        OrderStatuses.WaitingParts => "Ожидает запчастей",
        OrderStatuses.Ready => "Готов к выдаче",
        OrderStatuses.Closed => "Закрыт (выдан)",
        _ => "—"
    };

    public static string KindName(string? kind) => kind switch
    {
        LineKinds.Service => "Работа",
        LineKinds.Part => "Запчасть",
        _ => "—"
    };

    public static string RoleName(string? code) => code switch
    {
        RoleCodes.Admin => "Администратор",
        RoleCodes.Receiver => "Приёмщик",
        RoleCodes.Master => "Мастер",
        _ => code ?? ""
    };

    public static string MoveTypeName(string? type) => type switch
    {
        MoveTypes.Income => "Приход",
        MoveTypes.IssueToOrder => "Списание в заказ",
        MoveTypes.Correction => "Корректировка",
        MoveTypes.ReturnFromCancel => "Возврат при отмене",
        _ => type ?? ""
    };
}

[Table("roles")]
public class Role
{
    [Column("id")] public int Id { get; set; }
    [Column("code"), Required, MaxLength(32)] public string Code { get; set; } = "";
    [Column("name"), Required, MaxLength(100)] public string Name { get; set; } = "";
    public List<User> Users { get; set; } = new();
}

[Table("users")]
public class User
{
    [Column("id")] public int Id { get; set; }
    [Column("login"), Required, MaxLength(64)] public string Login { get; set; } = "";
    [Column("password_hash"), Required, MaxLength(255)] public string PasswordHash { get; set; } = "";
    [Column("full_name"), Required, MaxLength(200)] public string FullName { get; set; } = "";
    [Column("role_id")] public int RoleId { get; set; }
    public Role? Role { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;
    [Column("created_at")] public DateTime CreatedAt { get; set; } = DateTime.Now;

    [NotMapped] public string RoleName => Role?.Name ?? "";
    [NotMapped] public string IsActiveText => IsActive ? "Да" : "Нет";
    [NotMapped] public string CreatedText => CreatedAt.ToString("dd.MM.yyyy");
    public override string ToString() => $"{FullName} ({Login})";
}

[Table("clients")]
public class Client
{
    [Column("id")] public int Id { get; set; }
    [Column("full_name"), Required, MaxLength(200)] public string FullName { get; set; } = "";
    [Column("phone"), Required, MaxLength(40)] public string Phone { get; set; } = "";
    [Column("email"), MaxLength(150)] public string? Email { get; set; }
    [Column("passport"), MaxLength(100)] public string? Passport { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;

    [NotMapped] public string DisplayName => $"{FullName} ({Phone})";
    public override string ToString() => DisplayName;
}

[Table("spare_parts")]
public class SparePart
{
    [Column("id")] public int Id { get; set; }
    [Column("sku"), Required, MaxLength(64)] public string Sku { get; set; } = "";
    [Column("name"), Required, MaxLength(200)] public string Name { get; set; } = "";
    [Column("category"), MaxLength(100)] public string? Category { get; set; }
    [Column("price")] public decimal Price { get; set; }
    [Column("min_stock")] public decimal MinStock { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;

    [NotMapped] public string IsActiveText => IsActive ? "Да" : "Нет";
    [NotMapped] public string PriceText => Price.ToString("N2");
    public override string ToString() => $"{Sku} — {Name}";
}

[Table("services")]
public class ServiceItem
{
    [Column("id")] public int Id { get; set; }
    [Column("name"), Required, MaxLength(200)] public string Name { get; set; } = "";
    [Column("price")] public decimal Price { get; set; }
    [Column("is_active")] public bool IsActive { get; set; } = true;

    [NotMapped] public string PriceText => Price.ToString("N2");
    public override string ToString() => Name;
}

[Table("repair_orders")]
public class RepairOrder
{
    [Column("id")] public int Id { get; set; }
    [Column("number"), Required, MaxLength(32)] public string Number { get; set; } = "";
    [Column("date")] public DateTime Date { get; set; } = DateTime.Today;
    [Column("client_id")] public int ClientId { get; set; }
    public Client? Client { get; set; }
    [Column("device_type"), Required, MaxLength(100)] public string DeviceType { get; set; } = "";
    [Column("device_model"), Required, MaxLength(100)] public string DeviceModel { get; set; } = "";
    [Column("serial_number"), MaxLength(100)] public string? SerialNumber { get; set; }
    [Column("defect"), Required, MaxLength(500)] public string Defect { get; set; } = "";
    [Column("complectation"), MaxLength(500)] public string? Complectation { get; set; }
    [Column("status"), Required, MaxLength(20)] public string Status { get; set; } = OrderStatuses.Diagnosis;
    [Column("master_id")] public int? MasterId { get; set; }
    public User? Master { get; set; }
    [Column("total_sum")] public decimal TotalSum { get; set; }
    [Column("warranty_months")] public int WarrantyMonths { get; set; } = 3;
    [Column("created_by")] public int CreatedBy { get; set; }
    public User? Creator { get; set; }
    [Column("created_at")] public DateTime CreatedAt { get; set; } = DateTime.Now;
    [Column("closed_at")] public DateTime? ClosedAt { get; set; }
    [Column("comment"), MaxLength(500)] public string? Comment { get; set; }

    public List<OrderItem> Items { get; set; } = new();
    public List<StockMove> Moves { get; set; } = new();

    [NotMapped] public string StatusName => DisplayHelper.StatusName(Status);
    [NotMapped] public string DateText => Date.ToString("dd.MM.yyyy");
    [NotMapped] public string ClientName => Client?.FullName ?? "";
    [NotMapped] public string ClientPhone => Client?.Phone ?? "";
    [NotMapped] public string DeviceInfo => $"{DeviceType} {DeviceModel}";
    [NotMapped] public string CreatorName => Creator?.FullName ?? "";
    [NotMapped] public string MasterName => Master?.FullName ?? "—";
    [NotMapped] public decimal ServicesSum => Items.Where(i => i.ItemType == LineKinds.Service).Sum(i => i.Sum);
    [NotMapped] public decimal PartsSum => Items.Where(i => i.ItemType == LineKinds.Part).Sum(i => i.Sum);
    public override string ToString() => $"КВ № {Number} от {DateText}";
}

[Table("order_items")]
public class OrderItem
{
    [Column("id")] public int Id { get; set; }
    [Column("order_id")] public int OrderId { get; set; }
    public RepairOrder? Order { get; set; }
    [Column("item_type"), Required, MaxLength(16)] public string ItemType { get; set; } = LineKinds.Service;
    [Column("item_id")] public int ItemId { get; set; }
    [Column("description"), MaxLength(200)] public string? Description { get; set; }
    [Column("quantity")] public decimal Quantity { get; set; }
    [Column("price")] public decimal Price { get; set; }
    [Column("sum")] public decimal Sum { get; set; }

    [NotMapped] public string TypeName => DisplayHelper.KindName(ItemType);
    [NotMapped] public string ItemName => Description ?? "";
}

[Table("stock")]
public class Stock
{
    [Column("id")] public int Id { get; set; }
    [Column("spare_part_id")] public int SparePartId { get; set; }
    public SparePart? SparePart { get; set; }
    [Column("quantity")] public decimal Quantity { get; set; }
}

[Table("stock_moves")]
public class StockMove
{
    [Column("id")] public int Id { get; set; }
    [Column("spare_part_id")] public int SparePartId { get; set; }
    public SparePart? SparePart { get; set; }
    [Column("order_id")] public int? OrderId { get; set; }
    public RepairOrder? Order { get; set; }
    [Column("quantity_delta")] public decimal QuantityDelta { get; set; }
    [Column("move_date")] public DateTime MoveDate { get; set; } = DateTime.Now;
    [Column("move_type"), Required, MaxLength(20)] public string MoveType { get; set; } = MoveTypes.Income;
    [Column("comment"), MaxLength(300)] public string? Comment { get; set; }
}