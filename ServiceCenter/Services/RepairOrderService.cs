using Microsoft.EntityFrameworkCore;
using ServiceCenter.Data;
using ServiceCenter.Models;

namespace ServiceCenter.Services;

public static class RepairOrderService
{
    // Переходы статусов (ТЗ п.4.2.4)
    private static readonly Dictionary<string, List<string>> ValidTransitions = new()
    {
        [OrderStatuses.Diagnosis] = new() { OrderStatuses.Waiting, OrderStatuses.InWork },
        [OrderStatuses.Waiting] = new() { OrderStatuses.InWork },
        [OrderStatuses.InWork] = new() { OrderStatuses.WaitingParts, OrderStatuses.Ready },
        [OrderStatuses.WaitingParts] = new() { OrderStatuses.InWork },
        [OrderStatuses.Ready] = new() { OrderStatuses.Closed },
    };

    /// <summary>Генерация номера квитанции по шаблону КВ-ГГГГ-NNNNNN (ТЗ п.4.2.4.4).</summary>
    public static string NextNumber(AppDbContext db, DateTime date)
    {
        var prefix = $"КВ-{date.Year}-";
        var last = db.RepairOrders
            .Where(o => o.Number.StartsWith(prefix))
            .Select(o => o.Number)
            .OrderByDescending(n => n)
            .FirstOrDefault();
        var seq = 0;
        if (last != null) int.TryParse(last.Substring(prefix.Length), out seq);
        return prefix + (seq + 1).ToString("D6");
    }

    /// <summary>Создание нового заказа (ТЗ п.4.2.1.1).</summary>
    public static (int Id, string Number) Create(OrderInput input, User user)
    {
        if (string.IsNullOrWhiteSpace(input.DeviceType))
            throw new DomainException("Укажите тип устройства.");
        if (string.IsNullOrWhiteSpace(input.DeviceModel))
            throw new DomainException("Укажите модель устройства.");
        if (string.IsNullOrWhiteSpace(input.Defect))
            throw new DomainException("Опишите неисправность.");
        if (input.ClientId <= 0)
            throw new DomainException("Выберите клиента.");

        using var db = new AppDbContext();
        using var tx = db.Database.BeginTransaction();
        var number = NextNumber(db, input.Date);

        var order = new RepairOrder
        {
            Number = number,
            Date = input.Date.Date,
            DeviceType = input.DeviceType.Trim(),
            DeviceModel = input.DeviceModel.Trim(),
            SerialNumber = string.IsNullOrWhiteSpace(input.SerialNumber) ? null : input.SerialNumber.Trim(),
            Defect = input.Defect.Trim(),
            Complectation = string.IsNullOrWhiteSpace(input.Complectation) ? null : input.Complectation.Trim(),
            ClientId = input.ClientId,
            Status = OrderStatuses.Diagnosis,
            CreatedBy = user.Id,
            CreatedAt = DateTime.Now,
            WarrantyMonths = input.WarrantyMonths,
            Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
            Items = input.Items.Select(BuildItem).ToList()
        };

        RecalculateTotal(order);
        db.RepairOrders.Add(order);
        db.SaveChanges();
        tx.Commit();
        AuditService.Log(user, "Создание заказа", $"КВ № {number}", "OK");
        return (order.Id, order.Number);
    }

    /// <summary>Редактирование заказа (ТЗ п.4.2.4.6 — закрытый заказ редактировать нельзя).</summary>
    public static void Update(OrderInput input, User user)
    {
        using var db = new AppDbContext();
        using var tx = db.Database.BeginTransaction();
        var order = db.RepairOrders.Include(o => o.Items)
            .FirstOrDefault(o => o.Id == input.Id)
            ?? throw new DomainException("Заказ не найден.");

        if (order.Status == OrderStatuses.Closed)
            throw new DomainException("Закрытый заказ редактировать нельзя.");

        order.Date = input.Date.Date;
        order.DeviceType = input.DeviceType.Trim();
        order.DeviceModel = input.DeviceModel.Trim();
        order.SerialNumber = string.IsNullOrWhiteSpace(input.SerialNumber) ? null : input.SerialNumber.Trim();
        order.Defect = input.Defect.Trim();
        order.Complectation = string.IsNullOrWhiteSpace(input.Complectation) ? null : input.Complectation.Trim();
        order.ClientId = input.ClientId;
        order.MasterId = input.MasterId is > 0 ? input.MasterId : null;
        order.WarrantyMonths = input.WarrantyMonths;
        order.Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim();

        db.OrderItems.RemoveRange(order.Items);
        order.Items.Clear();
        foreach (var item in input.Items.Select(BuildItem))
        {
            item.OrderId = order.Id;
            order.Items.Add(item);
        }
        RecalculateTotal(order);
        db.SaveChanges();
        tx.Commit();
        AuditService.Log(user, "Изменение заказа", $"КВ № {order.Number}", "OK");
    }

    /// <summary>Смена статуса заказа (ТЗ п.4.2.4).</summary>
    public static void ChangeStatus(int orderId, string newStatus, User user)
    {
        using var db = new AppDbContext();
        using var tx = db.Database.BeginTransaction();
        var order = db.RepairOrders.Include(o => o.Items)
            .FirstOrDefault(o => o.Id == orderId)
            ?? throw new DomainException("Заказ не найден.");

        if (!ValidTransitions.TryGetValue(order.Status, out var allowed) || !allowed.Contains(newStatus))
            throw new DomainException($"Недопустимый переход: {DisplayHelper.StatusName(order.Status)} → {DisplayHelper.StatusName(newStatus)}.");

        var oldStatus = order.Status;
        order.Status = newStatus;

        // При переходе in_work → ready — списание запчастей (ТЗ п.4.2.4.1, 4.2.4.3)
        if (oldStatus == OrderStatuses.InWork && newStatus == OrderStatuses.Ready)
        {
            IssueParts(db, order);
        }

        // При переходе in_work → waiting_parts — заказ ждёт запчасти (ТЗ п.4.2.4.2)
        if (newStatus == OrderStatuses.WaitingParts)
        {
            // Запчасти не списаны, заказ ждёт
        }

        // При закрытии — фиксируем дату (ТЗ п.4.2.4.6)
        if (newStatus == OrderStatuses.Closed)
        {
            order.ClosedAt = DateTime.Now;
        }

        db.SaveChanges();
        tx.Commit();
        AuditService.Log(user, "Смена статуса",
            $"КВ № {order.Number}: {DisplayHelper.StatusName(oldStatus)} → {DisplayHelper.StatusName(newStatus)}", "OK");
    }

    /// <summary>Отмена заказа с возвратом запчастей (ТЗ п.4.2.3.4).</summary>
    public static void Cancel(int orderId, User user)
    {
        using var db = new AppDbContext();
        using var tx = db.Database.BeginTransaction();
        var order = db.RepairOrders.Include(o => o.Items)
            .FirstOrDefault(o => o.Id == orderId)
            ?? throw new DomainException("Заказ не найден.");

        if (order.Status == OrderStatuses.Closed)
            throw new DomainException("Закрытый заказ нельзя отменить.");

        // Возврат списанных запчастей на склад
        var moves = db.StockMoves.Where(m => m.OrderId == orderId && m.MoveType == MoveTypes.IssueToOrder).ToList();
        foreach (var move in moves)
        {
            var stock = db.Stocks.First(s => s.SparePartId == move.SparePartId);
            stock.Quantity += Math.Abs(move.QuantityDelta);
            db.StockMoves.Add(new StockMove
            {
                SparePartId = move.SparePartId,
                OrderId = orderId,
                QuantityDelta = Math.Abs(move.QuantityDelta),
                MoveType = MoveTypes.ReturnFromCancel,
                Comment = $"Возврат при отмене КВ № {order.Number}"
            });
        }

        order.Status = OrderStatuses.Closed;
        order.ClosedAt = DateTime.Now;
        order.Comment = (order.Comment ?? "") + " [ОТМЕНЁН]";
        db.SaveChanges();
        tx.Commit();
        AuditService.Log(user, "Отмена заказа", $"КВ № {order.Number}", "OK");
    }

    public static RepairOrder GetById(int id)
    {
        using var db = new AppDbContext();
        return db.RepairOrders
            .AsNoTracking()
            .Include(o => o.Items)
            .Include(o => o.Client)
            .Include(o => o.Creator)
            .Include(o => o.Master)
            .FirstOrDefault(o => o.Id == id)
            ?? throw new DomainException("Заказ не найден.");
    }

    public static List<OrderListItem> GetList(string? status, int? clientId,
        DateTime? dateFrom, DateTime? dateTo, string? search)
    {
        using var db = new AppDbContext();
        var q = db.RepairOrders.AsNoTracking()
            .Include(o => o.Client)
            .Include(o => o.Creator)
            .Include(o => o.Items)
            .AsQueryable();

        if (!string.IsNullOrEmpty(status)) q = q.Where(o => o.Status == status);
        if (clientId is > 0) q = q.Where(o => o.ClientId == clientId);
        if (dateFrom.HasValue) q = q.Where(o => o.Date >= dateFrom.Value.Date);
        if (dateTo.HasValue) q = q.Where(o => o.Date <= dateTo.Value.Date);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(o => o.Number.Contains(s) || o.Client.FullName.Contains(s) || o.Client.Phone.Contains(s));
        }

        return q.OrderByDescending(o => o.Date).ThenByDescending(o => o.Id)
            .ToList()
            .Select(o => new OrderListItem
            {
                Id = o.Id,
                Number = o.Number,
                Date = o.Date,
                ClientName = o.Client.FullName,
                ClientPhone = o.Client.Phone,
                DeviceInfo = $"{o.DeviceType} {o.DeviceModel}",
                Defect = o.Defect,
                Status = o.Status,
                StatusName = o.StatusName,
                ItemCount = o.Items.Count,
                TotalSum = o.TotalSum,
                CreatedByName = o.Creator?.FullName ?? "",
                MasterName = o.Master?.FullName ?? "—"
            })
            .ToList();
    }

    /// <summary>История обращений клиента (ТЗ п.4.2.1.2).</summary>
    public static List<ClientHistoryRow> GetClientHistory(int clientId)
    {
        using var db = new AppDbContext();
        return db.RepairOrders.AsNoTracking()
            .Where(o => o.ClientId == clientId)
            .OrderByDescending(o => o.Date)
            .Select(o => new ClientHistoryRow
            {
                OrderNumber = o.Number,
                DateText = o.Date.ToString("dd.MM.yyyy"),
                DeviceInfo = $"{o.DeviceType} {o.DeviceModel}",
                Defect = o.Defect,
                StatusName = o.Status,
                TotalSum = o.TotalSum
            })
            .ToList();
    }

    /// <summary>Отчёт по выручке с группировкой по мастерам (ТЗ п.4.2.6).</summary>
    public static List<RevenueRow> GetRevenueReport(DateTime from, DateTime to)
    {
        using var db = new AppDbContext();
        return db.RepairOrders.AsNoTracking()
            .Where(o => o.Status == OrderStatuses.Closed && o.Date >= from.Date && o.Date <= to.Date)
            .Include(o => o.Master)
            .Include(o => o.Items)
            .ToList()
            .GroupBy(o => o.Master?.FullName ?? "Не назначен")
            .Select(g => new RevenueRow
            {
                MasterName = g.Key,
                OrderCount = g.Count(),
                ServicesSum = g.Sum(o => o.Items.Where(i => i.ItemType == LineKinds.Service).Sum(i => i.Sum)),
                PartsSum = g.Sum(o => o.Items.Where(i => i.ItemType == LineKinds.Part).Sum(i => i.Sum))
            })
            .OrderByDescending(r => r.Total)
            .ToList();
    }

    /// <summary>Списание запчастей при переходе в "Готов к выдаче" (ТЗ п.4.2.4.1, 4.2.4.3).</summary>
    private static void IssueParts(AppDbContext db, RepairOrder order)
    {
        var partItems = order.Items.Where(i => i.ItemType == LineKinds.Part).ToList();
        foreach (var item in partItems)
        {
            var qty = Fmt.Qty(item.Quantity);
            var stock = db.Stocks.FirstOrDefault(s => s.SparePartId == item.ItemId)
                ?? throw new DomainException($"Запчасть не найдена на складе (ID: {item.ItemId}).");

            if (stock.Quantity < qty)
            {
                // Недостаточно запчастей — переводим в waiting_parts (ТЗ п.4.2.4.2)
                order.Status = OrderStatuses.WaitingParts;
                throw new DomainException($"Недостаточно на складе: {stock.SparePart?.Name} (остаток: {Fmt.QtyText(stock.Quantity)}, требуется: {Fmt.QtyText(qty)}). Заказ переведён в статус «Ожидает запчастей».");
            }

            stock.Quantity = Fmt.Qty(stock.Quantity - qty);
            db.StockMoves.Add(new StockMove
            {
                SparePartId = item.ItemId,
                OrderId = order.Id,
                QuantityDelta = -qty,
                MoveDate = DateTime.Now,
                MoveType = MoveTypes.IssueToOrder,
                Comment = $"Списание по КВ № {order.Number}"
            });
        }
    }

    private static OrderItem BuildItem(OrderItemInput input)
    {
        var qty = Fmt.Qty(input.Quantity);
        var price = Fmt.Money(input.Price);
        return new OrderItem
        {
            ItemType = input.ItemType,
            ItemId = input.ItemId,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim(),
            Quantity = qty,
            Price = price,
            Sum = Fmt.Money(qty * price)
        };
    }

    private static void RecalculateTotal(RepairOrder order)
    {
        order.TotalSum = Fmt.Money(order.Items.Sum(i => i.Sum));
    }
}