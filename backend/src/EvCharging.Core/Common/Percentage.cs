namespace EvCharging.Core.Common;

internal static class Percentage
{
    public static double Round(double value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
