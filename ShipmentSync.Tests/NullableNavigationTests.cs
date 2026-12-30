using Microsoft.EntityFrameworkCore;

namespace ShipmentSync.Tests;

// Test-only types: the Carrier navigation is nullable while CarrierId stays a non-nullable int.
public class NullableCarrier
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

public class NullableShipment
{
    public int Id { get; set; }
    public required string TrackingNumber { get; set; }

    public int CarrierId { get; set; }
    public NullableCarrier? Carrier { get; set; }
}

public sealed class NullableNavigationContext(string databaseName) : DbContext
{
    public DbSet<NullableCarrier> NullableCarriers => Set<NullableCarrier>();
    public DbSet<NullableShipment> NullableShipments => Set<NullableShipment>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlServer(
            $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Integrated Security=true;TrustServerCertificate=true");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.Entity<NullableShipment>()
            .HasOne(s => s.Carrier)
            .WithMany()
            .HasForeignKey(s => s.CarrierId)
            .IsConstrained(false);
}

public class NullableNavigationTests
{
    [Fact]
    public async Task Nullable_navigation_keeps_required_key_and_left_joins_the_orphan()
    {
        await using var admin = new NullableNavigationContext("ShipmentSync_Tests_NullableNavigation");
        await admin.Database.EnsureDeletedAsync();

        try
        {
            await admin.Database.EnsureCreatedAsync();

            await using (var db = new NullableNavigationContext("ShipmentSync_Tests_NullableNavigation"))
            {
                db.NullableShipments.Add(new NullableShipment { TrackingNumber = "TRK-2001", CarrierId = 999 });
                await db.SaveChangesAsync();
            }

            await using (var db = new NullableNavigationContext("ShipmentSync_Tests_NullableNavigation"))
            {
                var foreignKey = Assert.Single(db.Model.FindEntityType(typeof(NullableShipment))!.GetForeignKeys());
                Assert.True(foreignKey.IsRequired);

                var isNullable = await db.Database
                    .SqlQuery<int>($"""
                        SELECT CAST(is_nullable AS int) AS [Value]
                        FROM sys.columns
                        WHERE object_id = OBJECT_ID(N'dbo.NullableShipments') AND name = N'CarrierId'
                        """)
                    .SingleAsync();
                Assert.Equal(0, isNullable);

                var include = db.NullableShipments
                    .AsNoTracking()
                    .Include(s => s.Carrier);
                Assert.Contains("LEFT JOIN", include.ToQueryString());

                var shipments = await include.ToListAsync();
                var orphan = Assert.Single(shipments);
                Assert.Equal("TRK-2001", orphan.TrackingNumber);
                Assert.Null(orphan.Carrier);
            }
        }
        finally
        {
            await admin.Database.EnsureDeletedAsync();
        }
    }
}
