using EvCharging.Core.Energy;

namespace EvCharging.Api.IntegrationTests.Infrastructure;

public sealed class FakeGenerationDataSource : IGenerationDataSource
{
    private List<GenerationInterval> _data = [];

    public bool Unavailable { get; set; }

    public void Reset()
    {
        Unavailable = false;
        _data = [];
    }

    public void Fill(DateTimeOffset from, int count, Func<DateTimeOffset, double> cleanShare)
    {
        for (int i = 0; i < count; i++)
        {
            DateTimeOffset start = from.AddMinutes(30 * i);
            double clean = cleanShare(start);
            _data.Add(new GenerationInterval(
                start,
                start.AddMinutes(30),
                [
                    new FuelShare("wind", clean * 0.6),
                    new FuelShare("nuclear", clean * 0.4),
                    new FuelShare("gas", (100 - clean) * 0.8),
                    new FuelShare("imports", (100 - clean) * 0.2),
                ]));
        }
    }

    public Task<IReadOnlyList<GenerationInterval>> GetGenerationAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken)
    {
        if (Unavailable)
        {
            throw new GenerationDataUnavailableException("Simulated outage");
        }

        IReadOnlyList<GenerationInterval> result = _data.Where(i => i.To >= fromUtc && i.From < toUtc).ToList();
        return Task.FromResult(result);
    }
}
