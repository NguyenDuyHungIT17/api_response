using Egov.DBIP.Domain.Entities;
using Egov.DBIP.Infrastructure.Data;
using Egov.DBIP.Infrastructure.Repositories.Implements;
using Egov.DBIP.Infrastructure.Repositories.Interface;

namespace Egov.DBIP.Infrastructure.UnitOfWork
{
    public class BusinessUnitOfWork : IBusinessUnitOfWork   
    {
        private readonly BusinessContext _context;
        private readonly Dictionary<Type, object> _repositories = new();

        public BusinessUnitOfWork(BusinessContext context) => _context = context;

        public IBusinessRepository<TEntity> Repository<TEntity>() where TEntity : BaseEntity
        {
            if (!_repositories.ContainsKey(typeof(TEntity)))
                _repositories[typeof(TEntity)] = new BusinessRepository<TEntity>(_context);

            return (IBusinessRepository<TEntity>)_repositories[typeof(TEntity)];
        }

        public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();

        public void Dispose() => _context.Dispose();
    }
}
