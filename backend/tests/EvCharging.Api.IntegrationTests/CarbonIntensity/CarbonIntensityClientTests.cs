using System.Net;
using System.Text;
using EvCharging.Core.Energy;
using EvCharging.Infrastructure.CarbonIntensity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvCharging.Api.IntegrationTests.CarbonIntensity;

public sealed class CarbonIntensityClientTests
{
    private const string SampleResponse = """
        {"data":[
          {"from":"2026-11-28T23:30Z","to":"2026-11-29T00:00Z","generationmix":[
            {"fuel":"biomass","perc":5.1},{"fuel":"coal","perc":0},{"fuel":"imports","perc":11.9},
            {"fuel":"gas","perc":13.3},{"fuel":"nuclear","perc":16.2},{"fuel":"other","perc":1.8},
            {"fuel":"hydro","perc":0.9},{"fuel":"solar","perc":0},{"fuel":"wind","perc":50.8}]},
          {"from":"2026-11-29T00:00Z","to":"2026-11-29T00:30Z","generationmix":[
            {"fuel":"gas","perc":60},{"fuel":"wind","perc":40}]}
        ]}
        """;

    private static readonly DateTimeOffset From = new(2026, 11, 29, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset To = From.AddDays(3);

    [Fact]
    public async Task Requests_generation_range_in_api_format_and_parses_response()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.OK, SampleResponse);
        CarbonIntensityClient client = CreateClient(handler);

        IReadOnlyList<GenerationInterval> intervals = await client.GetGenerationAsync(From, To, CancellationToken.None);

        handler.LastRequest!.RequestUri!.PathAndQuery.ShouldBe("/generation/2026-11-29T00:00Z/2026-12-02T00:00Z");
        intervals.Count.ShouldBe(2);
        intervals[0].From.ShouldBe(new DateTimeOffset(2026, 11, 28, 23, 30, 0, TimeSpan.Zero));
        intervals[0].To.ShouldBe(From);
        intervals[0].Mix.Count.ShouldBe(9);
        intervals[0].CleanEnergyPercentage.ShouldBe(73.0, 0.0001);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    [InlineData(HttpStatusCode.BadRequest, """{"error":{"code":"400 Bad Request","message":"x"}}""")]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, "{}")]
    public async Task Wraps_upstream_failures(HttpStatusCode status, string body)
    {
        CarbonIntensityClient client = CreateClient(new StubHandler(status, body));

        await Should.ThrowAsync<GenerationDataUnavailableException>(() => client.GetGenerationAsync(From, To, CancellationToken.None));
    }

    [Fact]
    public async Task Cache_serves_repeated_requests_and_falls_back_to_last_good_data_during_outage()
    {
        StubHandler handler = new StubHandler(HttpStatusCode.OK, SampleResponse);
        MemoryCache cache = new MemoryCache(new MemoryCacheOptions());
        CachedGenerationDataSource source = new CachedGenerationDataSource(
            CreateClient(handler),
            cache,
            Options.Create(new CarbonIntensityOptions { CacheMinutes = 15, StaleFallbackHours = 12 }),
            NullLogger<CachedGenerationDataSource>.Instance);

        await source.GetGenerationAsync(From, To, CancellationToken.None);
        await source.GetGenerationAsync(From, To, CancellationToken.None);
        handler.CallCount.ShouldBe(1);

        cache.Remove($"generation:{From.UtcTicks}:{To.UtcTicks}:fresh");
        handler.Status = HttpStatusCode.ServiceUnavailable;

        IReadOnlyList<GenerationInterval> fallback = await source.GetGenerationAsync(From, To, CancellationToken.None);

        fallback.Count.ShouldBe(2);
        handler.CallCount.ShouldBe(2);
    }

    private static CarbonIntensityClient CreateClient(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.carbonintensity.org.uk/") });

    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; } = status;

        public HttpRequestMessage? LastRequest { get; private set; }

        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            CallCount++;
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
