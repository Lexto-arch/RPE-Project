using Microsoft.EntityFrameworkCore;
using PosSystem.App.Models;

namespace PosSystem.App.Data;

public class AppDbContext : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceItem> InvoiceItems => Set<InvoiceItem>();

    private readonly string _dbPath;

    public AppDbContext()
    {
        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TiendaRopaPOS");
        Directory.CreateDirectory(appDataDir);
        _dbPath = Path.Combine(appDataDir, "tienda_ropa.db");

        // Si existe base de datos previa de la version anterior, migrarla
        if (!File.Exists(_dbPath))
        {
            var oldDbPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "RestaurantePOS",
                "restaurante.db");
            if (File.Exists(oldDbPath))
            {
                try
                {
                    File.Copy(oldDbPath, _dbPath, overwrite: false);
                }
                catch
                {
                    // Si no se puede copiar, se usará la nueva vacía
                }
            }
        }
    }

    public AppDbContext(string dbPath)
    {
        _dbPath = dbPath;
    }

    public string DbPath => _dbPath;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite($"Data Source={_dbPath}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.Notes).HasMaxLength(500);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(e => e.Id);
            // No usar HasDefaultValue en propiedades bool/int: EF las omitiría del INSERT
            // y la BD antigua no tiene DEFAULT configurado, causando NOT NULL error.
            entity.Property(e => e.Code).HasMaxLength(50);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Price).HasColumnType("decimal(10,2)");
            entity.Property(e => e.Category).HasMaxLength(50);
            // IsActive, IsInventoryItem, StockQuantity, MinimumStock:
            // EF siempre los incluirá en el INSERT con el valor del objeto C#
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("Invoices");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Folio).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Discount).HasColumnType("decimal(10,2)");
            entity.Property(e => e.Subtotal).HasColumnType("decimal(10,2)");
            entity.Property(e => e.Total).HasColumnType("decimal(10,2)");
            entity.Property(e => e.PaymentMethod).HasMaxLength(50);
            entity.Property(e => e.Status).HasMaxLength(20).HasDefaultValue("Concluida");
            entity.Property(e => e.AccountName).HasMaxLength(100);
            entity.HasOne(e => e.Customer)
                  .WithMany(c => c.Invoices)
                  .HasForeignKey(e => e.CustomerId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<InvoiceItem>(entity =>
        {
            entity.ToTable("InvoiceItems");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10,2)");
            entity.Property(e => e.Subtotal).HasColumnType("decimal(10,2)");
            entity.HasOne(e => e.Invoice)
                  .WithMany(i => i.Items)
                  .HasForeignKey(e => e.InvoiceId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Product)
                  .WithMany(p => p.InvoiceItems)
                  .HasForeignKey(e => e.ProductId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
