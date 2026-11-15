using Microsoft.EntityFrameworkCore;

namespace PosSystem.App.Data;

public static class DbInitializer
{
    public static void Initialize()
    {
        using var context = new AppDbContext();
        context.Database.EnsureCreated();

        // ── Invoices: columnas agregadas en versión tienda ──────────────────
        try { context.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN Status TEXT DEFAULT 'Concluida';"); } catch { }
        try { context.Database.ExecuteSqlRaw("ALTER TABLE Invoices ADD COLUMN AccountName TEXT;"); } catch { }

        // ── Products: columnas que pueden faltar en BD copiada del restaurante ──
        try { context.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN Code TEXT NOT NULL DEFAULT '';"); } catch { }
        try { context.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN IsInventoryItem INTEGER NOT NULL DEFAULT 1;"); } catch { }
        try { context.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN StockQuantity INTEGER NOT NULL DEFAULT 0;"); } catch { }
        try { context.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN MinimumStock INTEGER NOT NULL DEFAULT 5;"); } catch { }
        try { context.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN IsActive INTEGER NOT NULL DEFAULT 1;"); } catch { }
        try { context.Database.ExecuteSqlRaw("ALTER TABLE Products ADD COLUMN Category TEXT;"); } catch { }

        // ── Customers: tabla puede no existir en BD vieja ──────────────────
        try
        {
            context.Database.ExecuteSqlRaw(@"
                CREATE TABLE IF NOT EXISTS Customers (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Name TEXT NOT NULL,
                    Phone TEXT,
                    Notes TEXT
                );");
        }
        catch { }
    }
}



