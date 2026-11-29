namespace EvCharging.Core.Energy;

public interface IGenerationDataSource
{
    Task<IReadOnlyList<GenerationInterval>> GetGenerationAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken);
}

public sealed class GenerationDataUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
