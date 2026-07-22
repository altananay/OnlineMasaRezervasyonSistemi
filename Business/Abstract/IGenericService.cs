using Core.Entities;

namespace Business.Abstract
{
    /// <summary>
    /// CRUD shape shared by every soft-deletable entity. Concrete service interfaces
    /// extend this and add only what is genuinely specific to their entity.
    /// </summary>
    public interface IGenericService<TEntity> where TEntity : class, IEntity, ISoftDeletable
    {
        Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default);

        Task<List<TEntity>> GetInactiveAsync(CancellationToken cancellationToken = default);

        /// <summary>Throws <see cref="Exceptions.NotFoundException"/> when the id does not exist.</summary>
        Task<TEntity> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

        Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default);

        Task DeactivateAsync(int id, CancellationToken cancellationToken = default);

        Task ReactivateAsync(int id, CancellationToken cancellationToken = default);
    }
}
