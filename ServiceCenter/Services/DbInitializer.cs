using Microsoft.EntityFrameworkCore;
using ServiceCenter.Data;
using ServiceCenter.Models;

namespace ServiceCenter.Services;

public static class DbInitializer
{
    public static void Initialize()
    {
        AppPaths.EnsureDirectories();
        using var db = new AppDbContext();
        db.Database.EnsureCreated();
        db.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON;");

        if (db.Roles.Any()) return;

        // === РОЛИ (ТЗ п.4.2) ===
        var adminRole = new Role { Code = RoleCodes.Admin, Name = "Администратор" };
        var receiverRole = new Role { Code = RoleCodes.Receiver, Name = "Приёмщик" };
        var masterRole = new Role { Code = RoleCodes.Master, Name = "Мастер" };
        db.Roles.AddRange(adminRole, receiverRole, masterRole);
        db.SaveChanges();

        // === ПОЛЬЗОВАТЕЛИ ===
        var admin = new User
        {
            Login = "admin",
            PasswordHash = PasswordHasher.Hash("Admin123!"),
            FullName = "Администратор системы",
            RoleId = adminRole.Id,
            Role = adminRole,
            IsActive = true
        };
        var receiver = new User
        {
            Login = "receiver",
            PasswordHash = PasswordHasher.Hash("Receiver123!"),
            FullName = "Иванов Иван Иванович",
            RoleId = receiverRole.Id,
            Role = receiverRole,
            IsActive = true
        };
        var master = new User
        {
            Login = "master",
            PasswordHash = PasswordHasher.Hash("Master123!"),
            FullName = "Петров Пётр Петрович",
            RoleId = masterRole.Id,
            Role = masterRole,
            IsActive = true
        };
        db.Users.AddRange(admin, receiver, master);
        db.SaveChanges();

        // === ЗАПЧАСТИ (ТЗ п.5.3 — контрольный пример) ===
        SparePart SP(string sku, string name, string? category, decimal price, decimal minStock, decimal initialQty)
        {
            var part = new SparePart { Sku = sku, Name = name, Category = category, Price = price, MinStock = minStock, IsActive = true };
            db.SpareParts.Add(part);
            db.SaveChanges();
            db.Stocks.Add(new Stock { SparePartId = part.Id, Quantity = initialQty });
            db.SaveChanges();
            return part;
        }

        var matr = SP("MATR-156-LED", "Матрица 15.6\" LED", "Матрицы", 4500, 3, 5);
        var therm = SP("THERM-MX4", "Термопаста ARCTIC MX-4", "Расходники", 200, 5, 12);
        SP("MATR-14-IPS", "Матрица 14\" IPS", "Матрицы", 5200, 2, 8);
        SP("BAT-56WH", "Аккумулятор 56Wh", "Аккумуляторы", 2200, 3, 10);
        SP("BAT-SAM-A51", "Аккумулятор Samsung A51", "Аккумуляторы", 900, 3, 6);
        SP("KB-LAPTOP-RU", "Клавиатура ноутбука RU", "Клавиатуры", 800, 5, 15);
        SP("DC-JACK-55", "Разъём питания DC 5.5x2.5", "Разъёмы", 120, 10, 30);
        SP("CHARGE-USB-C", "Порт зарядки USB-C", "Разъёмы", 250, 8, 20);
        SP("SSD-512-SATA", "SSD 512GB SATA", "Накопители", 2800, 4, 12);
        SP("RAM-DDR4-8G", "Оперативная память DDR4 8GB", "Память", 1800, 5, 18);
        SP("FAN-12V", "Кулер охлаждения 12V", "Системы охлаждения", 450, 5, 15);
        SP("SCREEN-IPH-11", "Дисплей iPhone 11", "Дисплеи", 5500, 2, 4);

        // === УСЛУГИ ===
        ServiceItem Svc(string name, decimal price)
        {
            var s = new ServiceItem { Name = name, Price = price, IsActive = true };
            db.Services.Add(s);
            db.SaveChanges();
            return s;
        }

        var diag = Svc("Диагностика", 500);
        var replMatr = Svc("Замена матрицы ноутбука", 1500);
        Svc("Чистка от пыли + замена термопасты", 900);
        Svc("Замена клавиатуры ноутбука", 1200);
        Svc("Замена аккумулятора", 600);
        Svc("Замена SSD/HDD + установка ОС", 1800);
        Svc("Замена/добавление оперативной памяти", 500);
        Svc("Замена дисплея смартфона", 2000);
        Svc("Замена порта зарядки", 1500);
        Svc("Установка ОС + драйверов", 1500);
        Svc("Удаление вирусов", 1200);
        Svc("Восстановление данных", 2500);

        // === КЛИЕНТЫ ===
        var client1 = new Client { FullName = "Иванов Иван Иванович", Phone = "+79991234567", Email = "ivanov@mail.ru", IsActive = true };
        var client2 = new Client { FullName = "Сидоров Алексей Петрович", Phone = "+79997654321", Email = "sidorov@mail.ru", IsActive = true };
        var client3 = new Client { FullName = "Козлова Елена Владимировна", Phone = "+79991112233", IsActive = true };
        db.Clients.AddRange(client1, client2, client3);
        db.SaveChanges();

        // === КОНТРОЛЬНЫЙ ПРИМЕР (ТЗ п.5.3) ===
        // Создаём заказ КВ-2026-000042 от 14.12.2026 напрямую через DbContext
        var orderDate = new DateTime(2026, 12, 14);
        var order = new RepairOrder
        {
            Number = "КВ-2026-000042",
            Date = orderDate,
            ClientId = client1.Id,
            Client = client1,
            DeviceType = "Ноутбук",
            DeviceModel = "Lenovo IdeaPad 3",
            SerialNumber = "123456789",
            Defect = "Не включается, трещина на матрице",
            Status = OrderStatuses.Diagnosis,
            CreatedBy = receiver.Id,
            Creator = receiver,
            WarrantyMonths = 3,
            CreatedAt = orderDate
        };
        db.RepairOrders.Add(order);
        db.SaveChanges();

        // Добавляем строки заказа
        var items = new List<OrderItem>
        {
            new OrderItem { OrderId = order.Id, ItemType = LineKinds.Service, ItemId = diag.Id, Description = "Диагностика", Quantity = 1, Price = 500, Sum = 500 },
            new OrderItem { OrderId = order.Id, ItemType = LineKinds.Service, ItemId = replMatr.Id, Description = "Замена матрицы ноутбука", Quantity = 1, Price = 1500, Sum = 1500 },
            new OrderItem { OrderId = order.Id, ItemType = LineKinds.Part, ItemId = matr.Id, Description = "Матрица 15.6\" LED", Quantity = 1, Price = 4500, Sum = 4500 },
            new OrderItem { OrderId = order.Id, ItemType = LineKinds.Part, ItemId = therm.Id, Description = "Термопаста ARCTIC MX-4", Quantity = 1, Price = 200, Sum = 200 }
        };
        db.OrderItems.AddRange(items);
        order.TotalSum = 6700;
        db.SaveChanges();

        // Проводим заказ: меняем статусы и списываем запчасти
        // diagnosis → in_work → ready → closed
        order.Status = OrderStatuses.InWork;
        order.MasterId = master.Id;
        order.Master = master;
        db.SaveChanges();

        // Списание запчастей (ТЗ п.4.2.4.3)
        var stockMatr = db.Stocks.First(s => s.SparePartId == matr.Id);
        stockMatr.Quantity = 4; // 5 → 4
        db.StockMoves.Add(new StockMove
        {
            SparePartId = matr.Id,
            OrderId = order.Id,
            QuantityDelta = -1,
            MoveType = MoveTypes.IssueToOrder,
            Comment = "Списание по КВ № КВ-2026-000042"
        });

        var stockTherm = db.Stocks.First(s => s.SparePartId == therm.Id);
        stockTherm.Quantity = 11; // 12 → 11
        db.StockMoves.Add(new StockMove
        {
            SparePartId = therm.Id,
            OrderId = order.Id,
            QuantityDelta = -1,
            MoveType = MoveTypes.IssueToOrder,
            Comment = "Списание по КВ № КВ-2026-000042"
        });

        order.Status = OrderStatuses.Ready;
        db.SaveChanges();

        order.Status = OrderStatuses.Closed;
        order.ClosedAt = DateTime.Now;
        db.SaveChanges();

        AuditService.Log(null, "Инициализация БД", "Создан контрольный пример КВ-2026-000042", "OK");

        // === ДЕМО-ЗАКАЗЫ (для демонстрации разных статусов) ===
        CreateDemoOrder(db, receiver, master, client2, "Смартфон", "Samsung Galaxy A51", "Разбит экран", OrderStatuses.Waiting, 2);
        CreateDemoOrder(db, receiver, master, client3, "ПК", "Core i5-12400", "Медленно работает", OrderStatuses.InWork, 5);
        CreateDemoOrder(db, receiver, master, client1, "Ноутбук", "ASUS VivoBook 15", "Сильно греется", OrderStatuses.Ready, 7);

        AuditService.Log(null, "Инициализация БД", "Созданы демо-данные", "OK");
    }

    private static void CreateDemoOrder(AppDbContext db, User receiver, User master, Client client,
        string deviceType, string deviceModel, string defect, string status, int daysAgo)
    {
        var date = DateTime.Today.AddDays(-daysAgo);
        var order = new RepairOrder
        {
            Number = RepairOrderService.NextNumber(db, date),
            Date = date,
            ClientId = client.Id,
            Client = client,
            DeviceType = deviceType,
            DeviceModel = deviceModel,
            Defect = defect,
            Status = status,
            CreatedBy = receiver.Id,
            Creator = receiver,
            MasterId = master.Id,
            Master = master,
            WarrantyMonths = 3,
            CreatedAt = date
        };
        db.RepairOrders.Add(order);
        db.SaveChanges();

        var diag = db.Services.First(s => s.Name == "Диагностика");
        db.OrderItems.Add(new OrderItem
        {
            OrderId = order.Id,
            ItemType = LineKinds.Service,
            ItemId = diag.Id,
            Description = "Диагностика",
            Quantity = 1,
            Price = 500,
            Sum = 500
        });
        order.TotalSum = 500;
        db.SaveChanges();
    }
}