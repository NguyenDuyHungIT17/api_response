using Egov.DBIP.Domain.Entities;
using Egov.DBIP.Infrastructure.Repositories.Interface;

namespace Egov.DBIP.Infrastructure.UnitOfWork
{
    public interface IBusinessUnitOfWork :IDisposable
    {
        IBusinessRepository<TEntity> Repository<TEntity>() where TEntity : BaseEntity;
        Task<int> SaveChangesAsync();
    }
}
