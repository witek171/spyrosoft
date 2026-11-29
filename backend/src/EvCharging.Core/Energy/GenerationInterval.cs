namespace EvCharging.Core.Energy;

public sealed record FuelShare(string Fuel, double Percentage)
{
    public bool IsClean => CleanEnergy.IsClean(Fuel);
}

public sealed record GenerationInterval(DateTimeOffset From, DateTimeOffset To, IReadOnlyList<FuelShare> Mix)
{
    public static readonly TimeSpan Length = TimeSpan.FromMinutes(30);

    public double CleanEnergyPercentage => Mix.Where(f => f.IsClean).Sum(f => f.Percentage);
}
