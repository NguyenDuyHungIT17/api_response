using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Egov.DBIP.Domain.Entities.DynamicWorkFlow
{
    public class WorkflowInstance
    {
        public Guid Id { get; set; }
        public Guid DefinitionId { get; set; }
        public WorkflowDefinition Definition { get; set; }
        public Guid RootEntityId { get; set; }
        public string Status { get; set; }
        public int CurrentOrder { get; set; }
        public ICollection<WorkflowInstanceStep> Steps { get; set; }
    }
}
