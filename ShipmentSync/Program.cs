using Microsoft.EntityFrameworkCore;
using ShipmentSync;

await RunAsync("Default", () => new DefaultContext("ShipmentSync_Default"));
await RunAsync("ExcludeForeignKeyFromMigrations", () => new ExcludedForeignKeyContext("ShipmentSync_ExcludedForeignKey"));
await RunAsync("IsConstrained(false)", () => new UnconstrainedContext("ShipmentSync_Unconstrained"));

static async Task RunAsync(string title, Func<ShippingContext> createContext)
{
    Console.WriteLine($"=== {title} ===");

    await using var admin = createContext();
    await admin.Database.EnsureDeletedAsync();

    try
    {
        await admin.Database.EnsureCreatedAsync();

        await using (var db = createContext())
        {
            await Scenario.SeedAsync(db);
        }

        await using (var db = createContext())
        {
            try
            {
                await Scenario.SaveOrphanAsync(db);
                Console.WriteLine("Saving the orphan shipment: succeeded");
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine($"Saving the orphan shipment: {nameof(DbUpdateException)}");
                Console.WriteLine($"  {ex.InnerException?.Message}");
            }
        }

        await using (var db = createContext())
        {
            Console.WriteLine($"FK constraint exists: {await Scenario.HasForeignKeyAsync(db)}");
            Console.WriteLine($"CarrierId index exists: {await Scenario.HasCarrierIdIndexAsync(db)}");

            var include = Scenario.IncludeQuery(db);
            Console.WriteLine();
            Console.WriteLine("-- Include query");
            Console.WriteLine(include.ToQueryString());
            var included = await include.ToListAsync();
            Console.WriteLine($"Rows: {included.Count}");
            foreach (var shipment in included)
            {
                Console.WriteLine($"  {shipment.TrackingNumber} -> {shipment.Carrier?.Name ?? "(null Carrier)"}");
            }

            var projection = Scenario.ProjectionQuery(db);
            Console.WriteLine();
            Console.WriteLine("-- Projection query");
            Console.WriteLine(projection.ToQueryString());
            var projected = await projection.ToListAsync();
            Console.WriteLine($"Rows: {projected.Count}");
            foreach (var row in projected)
            {
                Console.WriteLine($"  {row.TrackingNumber} -> {row.CarrierName ?? "(null CarrierName)"}");
            }

            var plain = await Scenario.PlainQuery(db).ToListAsync();
            Console.WriteLine();
            Console.WriteLine("-- Plain query (no navigation)");
            Console.WriteLine($"Rows: {plain.Count}");
            Console.WriteLine();
        }
    }
    finally
    {
        await admin.Database.EnsureDeletedAsync();
    }
}
