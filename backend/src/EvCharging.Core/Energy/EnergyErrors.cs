using EvCharging.Core.Common;

namespace EvCharging.Core.Energy;

public static class EnergyErrors
{
    public static Error InvalidChargingDuration(int min, int max) => new(
        "CHARGING_DURATION_INVALID",
        $"Charging duration must be a whole number of hours between {min} and {max}.",
        ErrorType.Validation);

    public static readonly Error NotEnoughForecastData = new(
        "FORECAST_DATA_INSUFFICIENT",
        "There is not enough continuous forecast data to find a charging window of this length.",
        ErrorType.Unprocessable);
}
