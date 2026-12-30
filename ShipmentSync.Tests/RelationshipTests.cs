using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShipmentSync;

namespace ShipmentSync.Tests;

public class RelationshipTests
{
    [Fact]
    public Task Default_rejects_the_orphan_shipment()
        => RunAsync(() => new DefaultContext("ShipmentSync_Tests_Default"), async createContext =>
        {
            await using (var db = createContext())
            {
                var exception = await Assert.ThrowsAsync<DbUpdateException>(() => Scenario.SaveOrphanAsync(db));

                // 547 is the SQL Server constraint violation error.
                Assert.Equal(547, Assert.IsType<SqlException>(exception.InnerException).Number);
            }

            await using (var db = createContext())
            {
                Assert.True(await Scenario.HasForeignKeyAsync(db));
                Assert.True(await Scenario.HasCarrierIdIndexAsync(db));
                Assert.Equal(2, await Scenario.PlainQuery(db).CountAsync());
            }
        });

    [Fact]
    public Task Excluded_foreign_key_saves_the_orphan_but_inner_joins_hide_it()
        => RunAsync(() => new ExcludedForeignKeyContext("ShipmentSync_Tests_ExcludedForeignKey"), async createContext =>
        {
            await using (var db = createContext())
            {
                await Scenario.SaveOrphanAsync(db);
            }

            await using (var db = createContext())
            {
                Assert.False(await Scenario.HasForeignKeyAsync(db));
                Assert.True(await Scenario.HasCarrierIdIndexAsync(db));

                var include = Scenario.IncludeQuery(db);
                Assert.Contains("INNER JOIN", include.ToQueryString());
                Assert.Equal(["TRK-1001", "TRK-1002"], (await include.ToListAsync()).Select(s => s.TrackingNumber));

                var projection = Scenario.ProjectionQuery(db);
                Assert.Contains("INNER JOIN", projection.ToQueryString());
                Assert.Equal(["TRK-1001", "TRK-1002"], (await projection.ToListAsync()).Select(r => r.TrackingNumber));

                Assert.Equal(3, (await Scenario.PlainQuery(db).ToListAsync()).Count);
            }
        });

    [Fact]
    public Task Unconstrained_saves_the_orphan_and_left_joins_keep_it()
        => RunAsync(() => new UnconstrainedContext("ShipmentSync_Tests_Unconstrained"), async createContext =>
        {
            await using (var db = createContext())
            {
                await Scenario.SaveOrphanAsync(db);
            }

            await using (var db = createContext())
            {
                Assert.False(await Scenario.HasForeignKeyAsync(db));
                Assert.True(await Scenario.HasCarrierIdIndexAsync(db));

                var include = Scenario.IncludeQuery(db);
                Assert.Contains("LEFT JOIN", include.ToQueryString());
                var included = await include.ToListAsync();
                Assert.Equal(3, included.Count);
                var orphan = included.Single(s => s.TrackingNumber == "TRK-1003");
                Assert.Null(orphan.Carrier);
                Assert.Equal(Scenario.MissingCarrierId, orphan.CarrierId);

                var projection = Scenario.ProjectionQuery(db);
                Assert.Contains("LEFT JOIN", projection.ToQueryString());
                var projected = await projection.ToListAsync();
                Assert.Equal(3, projected.Count);
                Assert.Null(projected.Single(r => r.TrackingNumber == "TRK-1003").CarrierName);

                Assert.Equal(3, (await Scenario.PlainQuery(db).ToListAsync()).Count);
            }
        });

    [Fact]
    public Task Orphan_query_returns_only_the_orphan_shipment()
        => RunAsync(() => new UnconstrainedContext("ShipmentSync_Tests_OrphanQuery"), async createContext =>
        {
            await using (var db = createContext())
            {
                await Scenario.SaveOrphanAsync(db);
            }

            await using (var db = createContext())
            {
                var orphans = await Scenario.OrphanQuery(db).ToListAsync();
                Assert.Equal(["TRK-1003"], orphans.Select(s => s.TrackingNumber));
            }
        });

    private static async Task RunAsync(
        Func<ShippingContext> createContext,
        Func<Func<ShippingContext>, Task> test)
    {
        await using var admin = createContext();
        await admin.Database.EnsureDeletedAsync();

        try
        {
            await admin.Database.EnsureCreatedAsync();

            await using (var db = createContext())
            {
                await Scenario.SeedAsync(db);
            }

            await test(createContext);
        }
        finally
        {
            await admin.Database.EnsureDeletedAsync();
        }
    }
}
