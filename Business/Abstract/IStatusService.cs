using Entity.Concrete;

namespace Business.Abstract
{
    /// <summary>
    /// Read-only lookup service. Statuses are seeded and never edited at runtime,
    /// so this does not extend <see cref="IGenericService{TEntity}"/>.
    /// </summary>
    public interface IStatusService
    {
        Task<List<Status>> GetAllAsync(CancellationToken cancellationToken = default);
    }
}
