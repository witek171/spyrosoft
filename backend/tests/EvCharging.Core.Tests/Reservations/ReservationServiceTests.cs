using EvCharging.Core.Chargers;
using EvCharging.Core.Common;
using EvCharging.Core.Reservations;
using Microsoft.Extensions.Time.Testing;
using static EvCharging.Core.Tests.TestData;

namespace EvCharging.Core.Tests.Reservations;

public class ReservationServiceTests
{
    private const string Alice = "alice";
    private const string Bob = "bob";

    private readonly FakeTimeProvider _time = new(Utc(2026, 12, 1, 10));
    private readonly InMemoryReservationRepository _reservations = new();
    private readonly ReservationService _service;

    public ReservationServiceTests()
    {
        _service = new ReservationService(_reservations, new InMemoryChargerRepository(), _time);
    }

    [Fact]
    public async Task Creates_reservation_with_end_derived_from_duration()
    {
        Result<Reservation> result = await Create(Alice, 1, Utc(2026, 12, 1, 12), 3);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Start.ShouldBe(Utc(2026, 12, 1, 12));
        result.Value.End.ShouldBe(Utc(2026, 12, 1, 15));
        result.Value.Status.ShouldBe(ReservationStatus.Active);
        _reservations.Items.ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData(12, 0, 1)]
    [InlineData(11, 0, 2)]
    [InlineData(13, 30, 1)]
    [InlineData(14, 0, 3)]
    [InlineData(11, 0, 6)]
    public async Task Rejects_overlapping_reservation_on_the_same_charger(int hour, int minute, int hours)
    {
        await Create(Alice, 1, Utc(2026, 12, 1, 12), 3);

        Result<Reservation> result = await Create(Bob, 1, Utc(2026, 12, 1, hour, minute), hours);

        result.Error.ShouldBe(ReservationErrors.SlotTaken);
    }

    [Fact]
    public async Task Allows_back_to_back_reservations()
    {
        await Create(Alice, 1, Utc(2026, 12, 1, 12), 2);

        (await Create(Bob, 1, Utc(2026, 12, 1, 14), 1)).IsSuccess.ShouldBeTrue();
        (await Create(Bob, 1, Utc(2026, 12, 1, 11), 1)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Allows_same_time_on_different_chargers()
    {
        await Create(Alice, 1, Utc(2026, 12, 1, 12), 2);

        (await Create(Bob, 2, Utc(2026, 12, 1, 12), 2)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Cancelled_reservation_frees_the_slot()
    {
        Result<Reservation> first = await Create(Alice, 1, Utc(2026, 12, 1, 12), 2);
        (await _service.CancelAsync(first.Value.Id, Alice, CancellationToken.None)).IsSuccess.ShouldBeTrue();

        (await Create(Bob, 1, Utc(2026, 12, 1, 12), 2)).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Reports_slot_taken_when_database_rejects_a_concurrent_insert()
    {
        _reservations.SimulateConcurrentInsert = true;

        Result<Reservation> result = await Create(Alice, 1, Utc(2026, 12, 1, 12), 1);

        result.Error.ShouldBe(ReservationErrors.SlotTaken);
    }

    [Fact]
    public async Task Rejects_unknown_charger()
    {
        Result<Reservation> result = await Create(Alice, 999, Utc(2026, 12, 1, 12), 1);

        result.Error!.Code.ShouldBe("CHARGER_NOT_FOUND");
    }

    [Fact]
    public async Task Validation_errors_are_returned_before_touching_storage()
    {
        Result<Reservation> result = await Create(Alice, 1, Utc(2026, 12, 1, 8), 1);

        result.Error.ShouldBe(ReservationErrors.StartInPast);
        _reservations.Items.ShouldBeEmpty();
    }

    [Fact]
    public async Task User_cannot_see_or_cancel_reservation_of_another_user()
    {
        Reservation reservation = (await Create(Alice, 1, Utc(2026, 12, 1, 12), 1)).Value;

        (await _service.GetForUserAsync(reservation.Id, Bob, CancellationToken.None)).Error.ShouldBe(ReservationErrors.NotFound);
        (await _service.CancelAsync(reservation.Id, Bob, CancellationToken.None)).Error.ShouldBe(ReservationErrors.NotFound);
        reservation.Status.ShouldBe(ReservationStatus.Active);
    }

    [Fact]
    public async Task Cannot_cancel_twice_or_after_start()
    {
        Reservation reservation = (await Create(Alice, 1, Utc(2026, 12, 1, 12), 1)).Value;
        Reservation other = (await Create(Alice, 2, Utc(2026, 12, 1, 11), 1)).Value;

        (await _service.CancelAsync(reservation.Id, Alice, CancellationToken.None)).IsSuccess.ShouldBeTrue();
        (await _service.CancelAsync(reservation.Id, Alice, CancellationToken.None)).Error.ShouldBe(ReservationErrors.AlreadyCancelled);

        _time.SetUtcNow(Utc(2026, 12, 1, 11, 15));
        (await _service.CancelAsync(other.Id, Alice, CancellationToken.None)).Error.ShouldBe(ReservationErrors.AlreadyStarted);
    }

    [Fact]
    public async Task Schedule_rejects_invalid_range()
    {
        Result<IReadOnlyList<Reservation>> reversed = await _service.GetScheduleAsync(null, Utc(2026, 12, 2), Utc(2026, 12, 1), CancellationToken.None);
        Result<IReadOnlyList<Reservation>> tooLong = await _service.GetScheduleAsync(null, Utc(2026, 12, 1), Utc(2027, 3, 1), CancellationToken.None);

        reversed.Error!.Code.ShouldBe("SCHEDULE_RANGE_INVALID");
        tooLong.Error!.Code.ShouldBe("SCHEDULE_RANGE_INVALID");
    }

    private Task<Core.Common.Result<Reservation>> Create(string user, int chargerId, DateTimeOffset start, int hours) =>
        _service.CreateAsync(new CreateReservationCommand(user, chargerId, start, hours), CancellationToken.None);

    private sealed class InMemoryChargerRepository : IChargerRepository
    {
        private static readonly List<Charger> Chargers =
        [
            new() { Id = 1, Code = "A", Name = "A", Location = "A", PowerKw = 50, ConnectorType = "CCS2" },
            new() { Id = 2, Code = "B", Name = "B", Location = "B", PowerKw = 50, ConnectorType = "CCS2" },
        ];

        public Task<IReadOnlyList<Charger>> GetAllAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<Charger>>(Chargers);

        public Task<Charger?> GetByIdAsync(int id, CancellationToken ct) => Task.FromResult(Chargers.FirstOrDefault(c => c.Id == id));
    }

    private sealed class InMemoryReservationRepository : IReservationRepository
    {
        public List<Reservation> Items { get; } = [];

        public bool SimulateConcurrentInsert { get; set; }

        public Task<Reservation?> GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.FirstOrDefault(r => r.Id == id));

        public Task<IReadOnlyList<Reservation>> GetByUserAsync(string userId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Reservation>>(Items.Where(r => r.UserId == userId).ToList());

        public Task<IReadOnlyList<Reservation>> GetActiveInRangeAsync(int? chargerId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Reservation>>(Items
                .Where(r => r.Status == ReservationStatus.Active && r.Start < to && r.End > from)
                .Where(r => chargerId is null || r.ChargerId == chargerId)
                .ToList());

        public Task<bool> HasOverlapAsync(int chargerId, DateTimeOffset start, DateTimeOffset end, CancellationToken ct) =>
            Task.FromResult(Items.Any(r => r.ChargerId == chargerId && r.Status == ReservationStatus.Active && r.Start < end && r.End > start));

        public Task<bool> TryAddAsync(Reservation reservation, CancellationToken ct)
        {
            if (SimulateConcurrentInsert)
            {
                return Task.FromResult(false);
            }

            Items.Add(reservation);
            return Task.FromResult(true);
        }

        public Task SaveChangesAsync(CancellationToken ct) => Task.CompletedTask;
    }
}
