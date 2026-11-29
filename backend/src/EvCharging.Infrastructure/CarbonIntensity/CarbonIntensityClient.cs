using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using EvCharging.Core.Energy;

namespace EvCharging.Infrastructure.CarbonIntensity;

public sealed class CarbonIntensityClient(HttpClient httpClient) : IGenerationDataSource
{
    private const string DateFormat = "yyyy-MM-dd'T'HH:mm'Z'";

    public async Task<IReadOnlyList<GenerationInterval>> GetGenerationAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken)
    {
        string path = $"generation/{Format(fromUtc)}/{Format(toUtc)}";

        try
        {
            using HttpResponseMessage response = await httpClient.GetAsync(path, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new GenerationDataUnavailableException(
                    $"Carbon Intensity API returned {(int)response.StatusCode} for {path}.");
            }

            GenerationResponse? body = await response.Content.ReadFromJsonAsync<GenerationResponse>(cancellationToken);

            return body?.Data?.Select(ToDomain).ToList()
                ?? throw new GenerationDataUnavailableException("Carbon Intensity API returned an empty body.");
        }
        catch (Exception ex) when (ex is not GenerationDataUnavailableException
                                   && !cancellationToken.IsCancellationRequested)
        {
            throw new GenerationDataUnavailableException("Carbon Intensity API is unavailable.", ex);
        }
    }

    private static string Format(DateTimeOffset value) =>
        value.UtcDateTime.ToString(DateFormat, CultureInfo.InvariantCulture);

    private static GenerationInterval ToDomain(GenerationPeriodDto dto) => new(
        dto.From,
        dto.To,
        (dto.GenerationMix ?? []).Select(f => new FuelShare(f.Fuel, f.Perc)).ToList());

    private sealed record GenerationResponse(
        [property: JsonPropertyName("data")] List<GenerationPeriodDto>? Data);

    private sealed record GenerationPeriodDto(
        [property: JsonPropertyName("from")] DateTimeOffset From,
        [property: JsonPropertyName("to")] DateTimeOffset To,
        [property: JsonPropertyName("generationmix")] List<FuelDto>? GenerationMix);

    private sealed record FuelDto(
        [property: JsonPropertyName("fuel")] string Fuel,
        [property: JsonPropertyName("perc")] double Perc);
}
