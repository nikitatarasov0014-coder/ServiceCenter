using Microsoft.EntityFrameworkCore;
using ServiceCenter.Data;
using ServiceCenter.Models;

namespace ServiceCenter.Services;

public static class ReportService
{
    public static List<StockRow> GetStock(DateTime date, int? warehouseId, int? categoryId, bool lowOnly)
    {
        using var db = new AppDbContext();
        var parts = db.SpareParts.AsNoTracking()
            .Where(p => p.IsActive)
            .ToList();

        var stocks = db.Stocks.AsNoTracking()
            .Include(s => s.SparePart)
            .ToList();

        var rows = new List<StockRow>();
        foreach (var stock in stocks)
        {
            if (stock.SparePart == null) continue;
            if (lowOnly && stock.Quantity >= stock.SparePart.MinStock) continue;

            rows.Add(new StockRow
            {
                Id = stock.Id,
                SparePartId = stock.SparePartId,
                Sku = stock.SparePart.Sku,
                SparePartName = stock.SparePart.Name,
                Category = stock.SparePart.Category ?? "",
                Quantity = stock.Quantity,
                MinStock = stock.SparePart.MinStock
            });
        }
        return rows.OrderBy(r => r.Sku).ToList();
    }
}