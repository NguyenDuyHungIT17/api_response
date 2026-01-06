using Egov.DBIP.Domain.Entities.DynamicWorkFlow;
using Microsoft.EntityFrameworkCore;

namespace Egov.DBIP.Infrastructure.Data
{
    public class BusinessContext : DbContext
    {
        #region DbSets
        public DbSet<WorkflowHistory> WorkflowHistory => Set<WorkflowHistory>();
        #endregion

        public BusinessContext(DbContextOptions<BusinessContext> options) : base(options)
        {
        }       
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(BusinessContext).Assembly);
            base.OnModelCreating(modelBuilder);
            // Configure your entity mappings here
        }
    }
}
