using Microsoft.EntityFrameworkCore;
using ServiceCenter.Models;

namespace ServiceCenter.Data;

public class AppDbContext : DbContext
{
    public static string DbPath { get; set; } =
        Path.Combine(AppContext.BaseDirectory, "service_center.db");

    public static string ConnectionString => $"Data Source={DbPath};Foreign Keys=True";

    public AppDbContext() { }
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<SparePart> SpareParts => Set<SparePart>();
    public DbSet<ServiceItem> Services => Set<ServiceItem>();
    public DbSet<RepairOrder> RepairOrders => Set<RepairOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<StockMove> StockMoves => Set<StockMove>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlite(ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Role>().HasIndex(x => x.Code).IsUnique();
        b.Entity<User>().HasIndex(x => x.Login).IsUnique();
        b.Entity<SparePart>().HasIndex(x => x.Sku).IsUnique();
        b.Entity<RepairOrder>().HasIndex(x => x.Number).IsUnique();
        b.Entity<RepairOrder>().HasIndex(x => x.Status);
        b.Entity<RepairOrder>().HasIndex(x => x.Date);
        b.Entity<Stock>().HasIndex(x => x.SparePartId).IsUnique();

        b.Entity<SparePart>().Property(x => x.Price).HasConversion<double>();
        b.Entity<SparePart>().Property(x => x.MinStock).HasConversion<double>();
        b.Entity<ServiceItem>().Property(x => x.Price).HasConversion<double>();
        b.Entity<OrderItem>().Property(x => x.Quantity).HasConversion<double>();
        b.Entity<OrderItem>().Property(x => x.Price).HasConversion<double>();
        b.Entity<OrderItem>().Property(x => x.Sum).HasConversion<double>();
        b.Entity<RepairOrder>().Property(x => x.TotalSum).HasConversion<double>();
        b.Entity<Stock>().Property(x => x.Quantity).HasConversion<double>();
        b.Entity<StockMove>().Property(x => x.QuantityDelta).HasConversion<double>();

        b.Entity<User>()
            .HasOne(x => x.Role).WithMany(x => x.Users)
            .HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<RepairOrder>()
            .HasOne(x => x.Client).WithMany()
            .HasForeignKey(x => x.ClientId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RepairOrder>()
            .HasOne(x => x.Creator).WithMany()
            .HasForeignKey(x => x.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        b.Entity<RepairOrder>()
            .HasOne(x => x.Master).WithMany()
            .HasForeignKey(x => x.MasterId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<RepairOrder>()
            .HasMany(x => x.Items).WithOne(x => x.Order)
            .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<RepairOrder>()
            .HasMany(x => x.Moves).WithOne(x => x.Order)
            .HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<Stock>()
            .HasOne(x => x.SparePart).WithMany()
            .HasForeignKey(x => x.SparePartId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<StockMove>()
            .HasOne(x => x.SparePart).WithMany()
            .HasForeignKey(x => x.SparePartId).OnDelete(DeleteBehavior.Restrict);
    }
}