namespace ServiceCenter.Models;

public class StockRow
{
    public int Id { get; set; }
    public int SparePartId { get; set; }
    public string Sku { get; set; } = "";
    public string SparePartName { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal MinStock { get; set; }
    public decimal Deviation => Quantity - MinStock;
    public bool IsLow => Quantity < MinStock;
    public string LowText => IsLow ? "Да" : "Нет";
}

public class OrderListItem
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateTime Date { get; set; }
    public string ClientName { get; set; } = "";
    public string ClientPhone { get; set; } = "";
    public string DeviceInfo { get; set; } = "";
    public string Defect { get; set; } = "";
    public string Status { get; set; } = "";
    public string StatusName { get; set; } = "";
    public int ItemCount { get; set; }
    public decimal TotalSum { get; set; }
    public string CreatedByName { get; set; } = "";
    public string MasterName { get; set; } = "";
    public string DateText => Date.ToString("dd.MM.yyyy");
}

public class OrderItemInput
{
    public string ItemType { get; set; } = LineKinds.Service;
    public int ItemId { get; set; }
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; } = 1;
    public decimal Price { get; set; }
    public decimal Sum => Quantity * Price;
}

public class OrderInput
{
    public int Id { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string DeviceType { get; set; } = "";
    public string DeviceModel { get; set; } = "";
    public string? SerialNumber { get; set; }
    public string Defect { get; set; } = "";
    public string? Complectation { get; set; }
    public int ClientId { get; set; }
    public int? MasterId { get; set; }
    public int WarrantyMonths { get; set; } = 3;
    public string? Comment { get; set; }
    public List<OrderItemInput> Items { get; set; } = new();
}

public class MovementRow
{
    public string Sku { get; set; } = "";
    public string SparePartName { get; set; } = "";
    public decimal OpeningQty { get; set; }
    public decimal IncomeQty { get; set; }
    public decimal OutcomeQty { get; set; }
    public decimal ClosingQty { get; set; }
}

public class RevenueRow
{
    public string MasterName { get; set; } = "";
    public int OrderCount { get; set; }
    public decimal ServicesSum { get; set; }
    public decimal PartsSum { get; set; }
    public decimal Total => ServicesSum + PartsSum;
}

public class AuditEntry
{
    public int Number { get; set; }
    public string DateText { get; set; } = "";
    public string Login { get; set; } = "";
    public string Role { get; set; } = "";
    public string Action { get; set; } = "";
    public string Object { get; set; } = "";
    public string Result { get; set; } = "";
}

public class BackupInfo
{
    public string FileName { get; set; } = "";
    public string FullPath { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public long SizeBytes { get; set; }
    public string SizeText => SizeBytes >= 1024 * 1024
        ? $"{SizeBytes / 1024.0 / 1024.0:0.0} МБ"
        : $"{SizeBytes / 1024.0:0.0} КБ";
    public string CreatedText => CreatedAt.ToString("dd.MM.yyyy HH:mm:ss");
}

public class ClientHistoryRow
{
    public string OrderNumber { get; set; } = "";
    public string DateText { get; set; } = "";
    public string DeviceInfo { get; set; } = "";
    public string Defect { get; set; } = "";
    public string StatusName { get; set; } = "";
    public decimal TotalSum { get; set; }
}