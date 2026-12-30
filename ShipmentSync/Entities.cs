namespace ShipmentSync;

public class Carrier
{
    public int Id { get; set; }
    public required string Name { get; set; }
}

public class Shipment
{
    public int Id { get; set; }
    public required string TrackingNumber { get; set; }

    // Non-nullable int, so the relationship is required.
    public int CarrierId { get; set; }
    public Carrier Carrier { get; set; } = null!;
}
