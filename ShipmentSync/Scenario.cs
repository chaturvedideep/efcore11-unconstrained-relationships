using Microsoft.EntityFrameworkCore;

namespace ShipmentSync;

public record ShipmentRow(string TrackingNumber, string? CarrierName);

public static class Scenario
{
    public const int MissingCarrierId = 999;

    // Two carriers and two shipments that point at them.
    public static async Task SeedAsync(ShippingContext db)
    {
        var alpine = new Carrier { Name = "Alpine Haulage" };
        var coastal = new Carrier { Name = "Coastal Freight" };

        db.Shipments.AddRange(
            new Shipment { TrackingNumber = "TRK-1001", Carrier = alpine },
            new Shipment { TrackingNumber = "TRK-1002", Carrier = coastal });

        await db.SaveChangesAsync();
    }

    // The third shipment arrives before its carrier.
    public static async Task SaveOrphanAsync(ShippingContext db)
    {
        db.Shipments.Add(new Shipment { TrackingNumber = "TRK-1003", CarrierId = MissingCarrierId });
        await db.SaveChangesAsync();
    }

    public static IQueryable<Shipment> IncludeQuery(ShippingContext db)
        => db.Shipments
            .AsNoTracking()
            .Include(s => s.Carrier)
            .OrderBy(s => s.TrackingNumber);

    public static IQueryable<ShipmentRow> ProjectionQuery(ShippingContext db)
        => db.Shipments
            .OrderBy(s => s.TrackingNumber)
            .Select(s => new ShipmentRow(s.TrackingNumber, s.Carrier.Name));

    public static IQueryable<Shipment> PlainQuery(ShippingContext db)
        => db.Shipments
            .AsNoTracking()
            .OrderBy(s => s.TrackingNumber);

    public static IQueryable<Shipment> OrphanQuery(ShippingContext db)
        => db.Shipments
            .AsNoTracking()
            .Where(s => !db.Carriers.Any(c => c.Id == s.CarrierId))
            .OrderBy(s => s.TrackingNumber);

    public static async Task<bool> HasForeignKeyAsync(ShippingContext db)
        => await db.Database
            .SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value]
                FROM sys.foreign_keys
                WHERE parent_object_id = OBJECT_ID(N'dbo.Shipments')
                """)
            .SingleAsync() > 0;

    public static async Task<bool> HasCarrierIdIndexAsync(ShippingContext db)
        => await db.Database
            .SqlQuery<int>($"""
                SELECT COUNT(*) AS [Value]
                FROM sys.indexes AS i
                JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                WHERE i.object_id = OBJECT_ID(N'dbo.Shipments') AND c.name = N'CarrierId'
                """)
            .SingleAsync() > 0;
}
