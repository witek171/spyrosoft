using EvCharging.Api.Contracts;
using EvCharging.Api.Http;
using EvCharging.Core.Common;
using EvCharging.Core.Energy;
using EvCharging.Core.Reservations;
using Microsoft.AspNetCore.Http.HttpResults;

namespace EvCharging.Api.Endpoints;

internal static class ReservationEndpoints
{
    private static readonly TimeSpan DefaultScheduleRange = TimeSpan.FromDays(14);

    public static IEndpointRouteBuilder MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/api/reservations").WithTags("Reservations");

        group.MapGet("/schedule", GetSchedule)
            .AcceptUserId()
            .WithName("GetReservationSchedule")
            .WithSummary("Booked (active) slots for the calendar, optionally for one charger. Defaults to the next 14 days.");

        group.MapGet("/", GetMine)
            .RequireUserId()
            .WithName("GetMyReservations")
            .WithSummary("All reservations of the current user (active and cancelled), newest first.");

        group.MapGet("/{id:guid}", GetById)
            .RequireUserId()
            .WithName("GetReservation")
            .WithSummary("A reservation of the current user.");

        group.MapPost("/", Create)
            .RequireUserId()
            .WithName("CreateReservation")
            .WithSummary("Book a charger. Returns 409 when the charger is already booked for part of that time.");

        group.MapPost("/{id:guid}/cancel", Cancel)
            .RequireUserId()
            .WithName("CancelReservation")
            .WithSummary("Cancel a reservation that has not started yet. The slot becomes available again.");

        return app;
    }

    private static async Task<Results<Ok<List<ScheduleEntryResponse>>, ProblemHttpResult>> GetSchedule(
        int? chargerId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        HttpContext http,
        ReservationService service,
        TimeProvider time,
        CancellationToken ct)
    {
        DateTimeOffset rangeFrom = from ?? UkTime.StartOfDayUtc(UkTime.Today(time));
        DateTimeOffset rangeTo = to ?? rangeFrom + DefaultScheduleRange;

        Result<IReadOnlyList<Reservation>> result = await service.GetScheduleAsync(chargerId, rangeFrom, rangeTo, ct);
        if (!result.IsSuccess)
        {
            return result.Error.ToProblem();
        }

        string? userId = UserIdentity.Read(http);
        return TypedResults.Ok(result.Value.Select(r => r.ToScheduleEntry(userId)).ToList());
    }

    private static async Task<Ok<List<ReservationResponse>>> GetMine(
        HttpContext http,
        ReservationService service,
        CancellationToken ct) =>
        TypedResults.Ok((await service.GetAllForUserAsync(UserIdentity.Get(http), ct)).Select(r => r.ToResponse()).ToList());

    private static async Task<Results<Ok<ReservationResponse>, ProblemHttpResult>> GetById(
        Guid id,
        HttpContext http,
        ReservationService service,
        CancellationToken ct)
    {
        Result<Reservation> result = await service.GetForUserAsync(id, UserIdentity.Get(http), ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse()) : result.Error.ToProblem();
    }

    private static async Task<Results<Created<ReservationResponse>, ProblemHttpResult>> Create(
        CreateReservationRequest request,
        HttpContext http,
        ReservationService service,
        CancellationToken ct)
    {
        CreateReservationCommand command = new CreateReservationCommand(UserIdentity.Get(http), request.ChargerId, request.Start, request.DurationHours);
        Result<Reservation> result = await service.CreateAsync(command, ct);

        return result.IsSuccess
            ? TypedResults.Created($"/api/reservations/{result.Value.Id}", result.Value.ToResponse())
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<ReservationResponse>, ProblemHttpResult>> Cancel(
        Guid id,
        HttpContext http,
        ReservationService service,
        CancellationToken ct)
    {
        Result<Reservation> result = await service.CancelAsync(id, UserIdentity.Get(http), ct);
        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse()) : result.Error.ToProblem();
    }
}
