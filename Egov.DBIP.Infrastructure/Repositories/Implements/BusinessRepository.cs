using Egov.DBIP.Domain.Entities;
using Egov.DBIP.Infrastructure.Data;
using Egov.DBIP.Infrastructure.Repositories.Interface;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Egov.DBIP.Infrastructure.Repositories.Implements
{
    public class BusinessRepository<TEntity> : IBusinessRepository<TEntity> where TEntity : BaseEntity
    {
        protected readonly BusinessContext _context;

        public BusinessRepository(BusinessContext context)
        {
            _context = context;
        }

        public async Task<TEntity?> GetByIdAsync(int id,
            Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
            bool asNoTracking = true)
        {
            IQueryable<TEntity> query = _context.Set<TEntity>();

            if (asNoTracking) query = query.AsNoTracking();
            if (include != null) query = include(query);

            return await query.FirstOrDefaultAsync(e => e.Id == id);
        }

        public async Task<List<TEntity>> GetListAsync(
            Expression<Func<TEntity, bool>>? filter = null,
            Func<IQueryable<TEntity>, IQueryable<TEntity>>? include = null,
            Func<IQueryable<TEntity>, IOrderedQueryable<TEntity>>? orderBy = null,
            bool asNoTracking = true)
        {
            IQueryable<TEntity> query = _context.Set<TEntity>();

            if (asNoTracking) query = query.AsNoTracking();
            if (filter != null) query = query.Where(filter);
            if (include != null) query = include(query);
            if (orderBy != null) query = orderBy(query);

            return await query.ToListAsync();
        }

        public async Task<TEntity> AddAsync(TEntity entity)
        {
            await _context.Set<TEntity>().AddAsync(entity);
            return entity;
        }

        public Task UpdateAsync(TEntity entity)
        {
            _context.Set<TEntity>().Update(entity);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(TEntity entity)
        {
            _context.Set<TEntity>().Remove(entity);
            return Task.CompletedTask;
        }
    }

}
