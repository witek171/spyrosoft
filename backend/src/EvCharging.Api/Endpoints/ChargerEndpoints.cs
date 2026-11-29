using EvCharging.Api.Contracts;
using EvCharging.Api.Http;
using EvCharging.Core.Chargers;
using EvCharging.Core.Reservations;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EvCharging.Api.Endpoints;

internal static class ChargerEndpoints
{
    public static IEndpointRouteBuilder MapChargerEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/api/chargers").WithTags("Chargers");

        group.MapGet("/", GetAll).WithName("GetChargers").WithSummary("All chargers that can be reserved.");
        group.MapGet("/{id:int}", GetById).WithName("GetCharger").WithSummary("A single charger.");

        return app;
    }

    private static async Task<Ok<List<ChargerResponse>>> GetAll(IChargerRepository chargers, CancellationToken ct) =>
        TypedResults.Ok((await chargers.GetAllAsync(ct)).Select(c => c.ToResponse()).ToList());

    private static async Task<Results<Ok<ChargerResponse>, ProblemHttpResult>> GetById(
        int id,
        IChargerRepository chargers,
        CancellationToken ct) =>
        await chargers.GetByIdAsync(id, ct) is { } charger
            ? TypedResults.Ok(charger.ToResponse())
            : ReservationErrors.ChargerNotFound(id).ToProblem();
}
