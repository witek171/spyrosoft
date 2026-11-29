namespace EvCharging.Core.Chargers;

public interface IChargerRepository
{
    Task<IReadOnlyList<Charger>> GetAllAsync(CancellationToken cancellationToken);

    Task<Charger?> GetByIdAsync(int id, CancellationToken cancellationToken);
}
