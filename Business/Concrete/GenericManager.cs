using Business.Abstract;
using Business.Exceptions;
using Core.DataAccess;
using Core.Entities;

namespace Business.Concrete
{
    /// <summary>
    /// Shared implementation of <see cref="IGenericService{TEntity}"/>. Deleting is
    /// always a soft delete — rows stay so historical reservations keep resolving.
    /// </summary>
    public abstract class GenericManager<TEntity> : IGenericService<TEntity>
        where TEntity : class, IEntity, ISoftDeletable
    {
        protected readonly IEntityRepository<TEntity> Repository;

        protected GenericManager(IEntityRepository<TEntity> repository)
        {
            Repository = repository;
        }

        public Task<List<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return Repository.GetAllAsync(e => e.IsActive, cancellationToken);
        }

        public Task<List<TEntity>> GetInactiveAsync(CancellationToken cancellationToken = default)
        {
            return Repository.GetAllAsync(e => !e.IsActive, cancellationToken);
        }

        public async Task<TEntity> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await Repository.GetAsync(e => e.Id == id, cancellationToken)
                ?? throw new NotFoundException(typeof(TEntity).Name, id);
        }

        public virtual Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            return Repository.AddAsync(entity, cancellationToken);
        }

        public virtual Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            return Repository.UpdateAsync(entity, cancellationToken);
        }

        public virtual Task DeactivateAsync(int id, CancellationToken cancellationToken = default)
        {
            return SetActiveAsync(id, false, cancellationToken);
        }

        public Task ReactivateAsync(int id, CancellationToken cancellationToken = default)
        {
            return SetActiveAsync(id, true, cancellationToken);
        }

        private async Task SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken)
        {
            TEntity entity = await GetByIdAsync(id, cancellationToken);
            entity.IsActive = isActive;

            await Repository.UpdateAsync(entity, cancellationToken);
        }
    }
}
