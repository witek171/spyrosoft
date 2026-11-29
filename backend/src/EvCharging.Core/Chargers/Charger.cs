namespace EvCharging.Core.Chargers;

public sealed class Charger
{
    public int Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public required string Location { get; init; }

    public required decimal PowerKw { get; init; }

    public required string ConnectorType { get; init; }
}
