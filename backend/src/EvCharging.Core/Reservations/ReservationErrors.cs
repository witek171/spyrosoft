using EvCharging.Core.Common;

namespace EvCharging.Core.Reservations;

public static class ReservationErrors
{
    public static Error InvalidDuration(int min, int max) => new(
        "RESERVATION_DURATION_INVALID",
        $"A reservation must last a whole number of hours between {min} and {max}.",
        ErrorType.Validation);

    public static readonly Error StartInPast = new(
        "RESERVATION_START_IN_PAST",
        "A reservation cannot start in the past.",
        ErrorType.Validation);

    public static readonly Error StartNotAligned = new(
        "RESERVATION_START_NOT_ALIGNED",
        "A reservation must start on a full hour or half hour (e.g. 14:00 or 14:30).",
        ErrorType.Validation);

    public static Error StartTooFarAhead(int maxDays) => new(
        "RESERVATION_START_TOO_FAR_AHEAD",
        $"A reservation can be made at most {maxDays} days in advance.",
        ErrorType.Validation);

    public static Error InvalidRange(int maxDays) => new(
        "SCHEDULE_RANGE_INVALID",
        $"'from' must be earlier than 'to' and the range cannot exceed {maxDays} days.",
        ErrorType.Validation);

    public static Error ChargerNotFound(int chargerId) => new(
        "CHARGER_NOT_FOUND",
        $"Charger {chargerId} does not exist.",
        ErrorType.NotFound);

    public static readonly Error SlotTaken = new(
        "RESERVATION_SLOT_TAKEN",
        "This charger is already reserved for part of the selected time. Choose another time or charger.",
        ErrorType.Conflict);

    public static readonly Error NotFound = new(
        "RESERVATION_NOT_FOUND",
        "Reservation not found.",
        ErrorType.NotFound);

    public static readonly Error AlreadyCancelled = new(
        "RESERVATION_ALREADY_CANCELLED",
        "This reservation has already been cancelled.",
        ErrorType.Conflict);

    public static readonly Error AlreadyStarted = new(
        "RESERVATION_ALREADY_STARTED",
        "A reservation that has already started cannot be cancelled.",
        ErrorType.Conflict);
}
