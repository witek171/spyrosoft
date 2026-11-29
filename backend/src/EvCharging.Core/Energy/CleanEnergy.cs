namespace EvCharging.Core.Energy;

public static class CleanEnergy
{
    private static readonly HashSet<string> CleanFuels =
        new(StringComparer.OrdinalIgnoreCase) { "biomass", "nuclear", "hydro", "wind", "solar" };

    public static IReadOnlyCollection<string> Fuels => CleanFuels;

    public static bool IsClean(string fuel) => CleanFuels.Contains(fuel);
}
