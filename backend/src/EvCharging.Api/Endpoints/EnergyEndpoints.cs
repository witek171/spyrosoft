using EvCharging.Api.Contracts;
using EvCharging.Api.Http;
using EvCharging.Core.Common;
using EvCharging.Core.Energy;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EvCharging.Api.Endpoints;

internal static class EnergyEndpoints
{
    public static IEndpointRouteBuilder MapEnergyEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/api").WithTags("Energy");

        group.MapGet("/energy-mix", GetEnergyMix)
            .WithName("GetEnergyMix")
            .WithSummary("Average GB generation mix and clean energy share for today, tomorrow and the day after.")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("/energy-mix/intervals", GetIntervals)
            .WithName("GetEnergyMixIntervals")
            .WithSummary("Half-hourly generation mix for the same three days (for charts).")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapGet("/charging-window", GetChargingWindow)
            .WithName("GetChargingWindow")
            .WithSummary("Cleanest window to charge for the given number of hours (1-6), searched over tomorrow and the day after.")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<Ok<EnergyMixResponse>> GetEnergyMix(EnergyMixService service, CancellationToken ct) =>
        TypedResults.Ok((await service.GetDailyMixAsync(ct)).ToResponse());

    private static async Task<Ok<List<EnergyIntervalResponse>>> GetIntervals(EnergyMixService service, CancellationToken ct) =>
        TypedResults.Ok((await service.GetIntervalsAsync(ct)).Select(i => i.ToResponse()).ToList());

    private static async Task<Results<Ok<ChargingWindowResponse>, ProblemHttpResult>> GetChargingWindow(
        int? durationHours,
        ChargingWindowService service,
        CancellationToken ct)
    {
        Result<ChargingWindowRecommendation> result = await service.FindCleanestAsync(durationHours ?? 0, ct);

        return result.IsSuccess
            ? TypedResults.Ok(result.Value.ToResponse())
            : result.Error.ToProblem();
    }
}
