using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using Xunit;

namespace PosSystem.Tests;

public class DatabaseTests
{
    [Fact]
    public void DatabaseCreatesSuccessfully()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), $"possystem-tests-{Guid.NewGuid():N}.db");

        try
        {
            var options = new DbContextOptionsBuilder<TestContext>()
                .UseSqlite($"Data Source={tempDbPath}")
                .Options;

            using (var context = new TestContext(options))
            {
                context.Database.EnsureDeleted();
                context.Database.EnsureCreated();
                Assert.True(File.Exists(tempDbPath));
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(tempDbPath))
            {
                try { File.Delete(tempDbPath); } catch { }
            }
        }
    }
}

public class TestContext : DbContext
{
    public TestContext(DbContextOptions<TestContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
    }
}
