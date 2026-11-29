using System.Net;
using System.Net.Http.Json;
using EvCharging.Api.Contracts;
using EvCharging.Api.IntegrationTests.Infrastructure;
using EvCharging.Core.Reservations;
using Microsoft.Extensions.DependencyInjection;

namespace EvCharging.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class ReservationApiTests(ApiFactory factory) : IAsyncLifetime
{
    private static readonly DateTimeOffset Tomorrow = ApiFactory.Today.AddDays(1);

    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();

    public Task InitializeAsync() => factory.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Lists_seeded_chargers()
    {
        List<ChargerResponse>? chargers = await factory.CreateClient().GetFromJsonAsync<List<ChargerResponse>>("/api/chargers");

        chargers!.Count.ShouldBeGreaterThanOrEqualTo(3);
        chargers.ShouldAllBe(c => c.Code != "" && c.Location != "");
    }

    [Fact]
    public async Task Creates_reservation_and_lists_it_for_its_owner_only()
    {
        HttpClient alice = factory.CreateClientFor(_alice);

        HttpResponseMessage response = await alice.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(14), 2));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        ReservationResponse created = await response.ReadAsync<ReservationResponse>();
        response.Headers.Location!.ToString().ShouldBe($"/api/reservations/{created.Id}");
        created.Start.ShouldBe(Tomorrow.AddHours(14));
        created.End.ShouldBe(Tomorrow.AddHours(16));
        created.Charger.Id.ShouldBe(1);
        created.Status.ShouldBe(ReservationStatus.Active);

        List<ReservationResponse> mine = await (await alice.GetAsync("/api/reservations")).ReadAsync<List<ReservationResponse>>();
        mine.ShouldHaveSingleItem().Id.ShouldBe(created.Id);

        List<ReservationResponse> bobs = await (await factory.CreateClientFor(_bob).GetAsync("/api/reservations")).ReadAsync<List<ReservationResponse>>();
        bobs.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rejects_overlapping_reservation_of_the_same_charger_with_409()
    {
        await factory.CreateClientFor(_alice).PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(14), 3));

        HttpResponseMessage response = await factory.CreateClientFor(_bob).PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(16), 2));

        (await response.ShouldBeProblemAsync(HttpStatusCode.Conflict)).ShouldBe("RESERVATION_SLOT_TAKEN");
    }

    [Fact]
    public async Task Allows_same_time_on_another_charger_and_back_to_back_on_the_same_one()
    {
        HttpClient alice = factory.CreateClientFor(_alice);
        HttpClient bob = factory.CreateClientFor(_bob);
        await alice.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(14), 2));

        (await bob.PostAsJsonAsync("/api/reservations", Request(2, Tomorrow.AddHours(14), 2))).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await bob.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(16), 1))).StatusCode.ShouldBe(HttpStatusCode.Created);
        (await bob.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(13), 1))).StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Only_one_of_many_concurrent_requests_for_the_same_slot_succeeds()
    {
        IEnumerable<Task<HttpResponseMessage>> requests = Enumerable.Range(0, 8).Select(_ =>
            factory.CreateClientFor(Guid.NewGuid()).PostAsJsonAsync("/api/reservations", Request(3, Tomorrow.AddHours(9), 2)));

        HttpResponseMessage[] responses = await Task.WhenAll(requests);

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(7);
    }

    [Fact]
    public async Task Database_constraint_rejects_overlap_even_without_the_application_check()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        IReservationRepository repository = scope.ServiceProvider.GetRequiredService<IReservationRepository>();
        ReservationService service = scope.ServiceProvider.GetRequiredService<ReservationService>();
        await service.CreateAsync(new CreateReservationCommand("a", 1, Tomorrow.AddHours(8), 2), CancellationToken.None);

        Reservation? overlapping = typeof(Reservation)
            .GetMethod("Create", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, [1, "b", Tomorrow.AddHours(9), 1, ApiFactory.Now]) as Reservation;

        (await repository.TryAddAsync(overlapping!, CancellationToken.None)).ShouldBeFalse();
    }

    [Theory]
    [InlineData(-1, 1, "RESERVATION_START_IN_PAST")]
    [InlineData(2, 0, "RESERVATION_DURATION_INVALID")]
    [InlineData(2, 7, "RESERVATION_DURATION_INVALID")]
    public async Task Rejects_invalid_reservation_with_400(int startInHours, int duration, string expectedCode)
    {
        DateTimeOffset start = ApiFactory.Now.AddHours(startInHours);

        HttpResponseMessage response = await factory.CreateClientFor(_alice).PostAsJsonAsync("/api/reservations", Request(1, start, duration));

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).ShouldBe(expectedCode);
    }

    [Fact]
    public async Task Rejects_unknown_charger_with_404()
    {
        HttpResponseMessage response = await factory.CreateClientFor(_alice).PostAsJsonAsync("/api/reservations", Request(12345, Tomorrow, 1));

        (await response.ShouldBeProblemAsync(HttpStatusCode.NotFound)).ShouldBe("CHARGER_NOT_FOUND");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-uuid")]
    public async Task Requires_user_id_header(string? header)
    {
        HttpClient client = factory.CreateClient();
        if (header is not null)
        {
            client.DefaultRequestHeaders.Add("X-User-Id", header);
        }

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow, 1));

        (await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest)).ShouldBe("USER_ID_MISSING");
    }

    [Fact]
    public async Task Cancelling_frees_the_slot_and_keeps_history()
    {
        HttpClient alice = factory.CreateClientFor(_alice);
        ReservationResponse created = await (await alice.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(18), 2))).ReadAsync<ReservationResponse>();

        HttpResponseMessage cancel = await alice.PostAsync($"/api/reservations/{created.Id}/cancel", null);

        cancel.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await cancel.ReadAsync<ReservationResponse>()).Status.ShouldBe(ReservationStatus.Cancelled);
        HttpResponseMessage again = await factory.CreateClientFor(_bob).PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(18), 2));
        again.StatusCode.ShouldBe(HttpStatusCode.Created);

        List<ReservationResponse> history = await (await alice.GetAsync("/api/reservations")).ReadAsync<List<ReservationResponse>>();
        history.ShouldHaveSingleItem().Status.ShouldBe(ReservationStatus.Cancelled);
    }

    [Fact]
    public async Task Cannot_cancel_reservation_of_another_user()
    {
        ReservationResponse created = await (await factory.CreateClientFor(_alice).PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(18), 1)))
            .ReadAsync<ReservationResponse>();

        HttpResponseMessage response = await factory.CreateClientFor(_bob).PostAsync($"/api/reservations/{created.Id}/cancel", null);

        (await response.ShouldBeProblemAsync(HttpStatusCode.NotFound)).ShouldBe("RESERVATION_NOT_FOUND");
    }

    [Fact]
    public async Task Cannot_cancel_reservation_that_already_started()
    {
        HttpClient alice = factory.CreateClientFor(_alice);
        ReservationResponse created = await (await alice.PostAsJsonAsync("/api/reservations", Request(1, ApiFactory.Now.AddHours(1), 2)))
            .ReadAsync<ReservationResponse>();
        factory.Time.Advance(TimeSpan.FromMinutes(90));

        HttpResponseMessage response = await alice.PostAsync($"/api/reservations/{created.Id}/cancel", null);

        (await response.ShouldBeProblemAsync(HttpStatusCode.Conflict)).ShouldBe("RESERVATION_ALREADY_STARTED");
    }

    [Fact]
    public async Task Schedule_shows_active_slots_per_charger_and_marks_own_ones()
    {
        HttpClient alice = factory.CreateClientFor(_alice);
        HttpClient bob = factory.CreateClientFor(_bob);
        ReservationResponse mine = await (await alice.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(8), 1))).ReadAsync<ReservationResponse>();
        await bob.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(10), 1));
        await bob.PostAsJsonAsync("/api/reservations", Request(2, Tomorrow.AddHours(10), 1));
        ReservationResponse cancelled = await (await bob.PostAsJsonAsync("/api/reservations", Request(1, Tomorrow.AddHours(12), 1))).ReadAsync<ReservationResponse>();
        await bob.PostAsync($"/api/reservations/{cancelled.Id}/cancel", null);

        List<ScheduleEntryResponse> schedule = await (await alice.GetAsync("/api/reservations/schedule?chargerId=1")).ReadAsync<List<ScheduleEntryResponse>>();

        schedule.Count.ShouldBe(2);
        schedule.ShouldAllBe(s => s.ChargerId == 1);
        schedule.Single(s => s.IsMine).Id.ShouldBe(mine.Id);

        List<ScheduleEntryResponse> all = await (await factory.CreateClient().GetAsync("/api/reservations/schedule")).ReadAsync<List<ScheduleEntryResponse>>();
        all.Count.ShouldBe(3);
        all.ShouldAllBe(s => !s.IsMine);
    }

    private static CreateReservationRequest Request(int chargerId, DateTimeOffset start, int hours) => new(chargerId, start, hours);
}
