using Egov.DBIP.Domain.Entities.DynamicWorkFlow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Egov.DBIP.Infrastructure.Configuration.DynamicWorkFlow
{
    public class WorkflowHistoryConfiguration : IEntityTypeConfiguration<WorkflowHistory>
    {
        public void Configure(EntityTypeBuilder<WorkflowHistory> builder)
        {
            builder.ToTable("tbSysWorkflowHistory");
            builder.HasKey(u => u.Id);
        }         
    }
}
