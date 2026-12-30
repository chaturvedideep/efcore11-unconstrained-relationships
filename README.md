# EF Core 11: relationships without a foreign key constraint

A small logistics sample. Shipments are synced from another system and may arrive before their carrier.
The same required `Shipment` to `Carrier` relationship is configured three ways:

| Configuration | FK constraint | Saving an orphan | `Include` / projection join | Rows from `Include` / projection / plain query |
| --- | --- | --- | --- | --- |
| Default | yes | fails | `INNER JOIN` | 2 / 2 / 2 |
| `ExcludeForeignKeyFromMigrations()` | no | succeeds | `INNER JOIN` | 2 / 2 / 3 |
| `IsConstrained(false)` | no | succeeds | `LEFT JOIN` | 3 / 3 / 3 |

The `CarrierId` index is created in all three.

With `IsConstrained(false)`, the orphan's `Carrier` navigation and the projected carrier name are `null`,
even though the C# navigation property is declared non-nullable. Code reading them must handle that.

The schema is created with `EnsureCreated`, not with migration files.

## Requirements

- .NET 11 SDK
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)

## Run

```
dotnet run --project ShipmentSync
dotnet test
```

The program and the tests create their own `ShipmentSync_*` databases and drop them when they finish.
`output.txt` holds the output of one program run.
