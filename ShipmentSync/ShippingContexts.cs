using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ShipmentSync;

// One context type per configuration: EF Core caches the model per context type.
public abstract class ShippingContext(string databaseName) : DbContext
{
    public DbSet<Carrier> Carriers => Set<Carrier>();
    public DbSet<Shipment> Shipments => Set<Shipment>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlServer(
            $@"Server=(localdb)\MSSQLLocalDB;Database={databaseName};Integrated Security=true;TrustServerCertificate=true");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => ConfigureCarrier(
            modelBuilder.Entity<Shipment>()
                .HasOne(s => s.Carrier)
                .WithMany()
                .HasForeignKey(s => s.CarrierId));

    protected abstract void ConfigureCarrier(ReferenceCollectionBuilder<Carrier, Shipment> relationship);
}

public sealed class DefaultContext(string databaseName) : ShippingContext(databaseName)
{
    protected override void ConfigureCarrier(ReferenceCollectionBuilder<Carrier, Shipment> relationship)
    {
    }
}

public sealed class ExcludedForeignKeyContext(string databaseName) : ShippingContext(databaseName)
{
    protected override void ConfigureCarrier(ReferenceCollectionBuilder<Carrier, Shipment> relationship)
        => relationship.ExcludeForeignKeyFromMigrations();
}

public sealed class UnconstrainedContext(string databaseName) : ShippingContext(databaseName)
{
    protected override void ConfigureCarrier(ReferenceCollectionBuilder<Carrier, Shipment> relationship)
        => relationship.IsConstrained(false);
}
