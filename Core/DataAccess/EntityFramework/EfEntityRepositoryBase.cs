using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Core.Entities;

namespace Core.DataAccess.EntityFramework
{
    /// <summary>
    /// Base EF Core implementation of <see cref="IEntityRepository{TEntity}"/>.
    /// The context is injected and owned by the DI container (scoped per request) —
    /// this type must never construct or dispose one itself.
    /// </summary>
    public abstract class EfEntityRepositoryBase<TEntity, TContext> : IEntityRepository<TEntity>
        where TEntity : class, IEntity
        where TContext : DbContext
    {
        protected readonly TContext Context;

        protected EfEntityRepositoryBase(TContext context)
        {
            Context = context;
        }

        public async Task<List<TEntity>> GetAllAsync(
            Expression<Func<TEntity, bool>>? filter = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<TEntity> query = Context.Set<TEntity>().AsNoTracking();

            if (filter is not null)
            {
                query = query.Where(filter);
            }

            return await query.ToListAsync(cancellationToken);
        }

        public Task<TEntity?> GetAsync(
            Expression<Func<TEntity, bool>> filter,
            CancellationToken cancellationToken = default)
        {
            return Context.Set<TEntity>()
                .AsNoTracking()
                .FirstOrDefaultAsync(filter, cancellationToken);
        }

        public Task<bool> AnyAsync(
            Expression<Func<TEntity, bool>> filter,
            CancellationToken cancellationToken = default)
        {
            return Context.Set<TEntity>().AnyAsync(filter, cancellationToken);
        }

        public async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            await Context.Set<TEntity>().AddAsync(entity, cancellationToken);
            await Context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            Context.Set<TEntity>().Update(entity);
            await Context.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            Context.Set<TEntity>().Remove(entity);
            await Context.SaveChangesAsync(cancellationToken);
        }
    }
}
