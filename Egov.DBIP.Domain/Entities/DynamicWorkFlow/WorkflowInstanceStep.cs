using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Egov.DBIP.Domain.Entities.DynamicWorkFlow
{
    public class WorkflowInstanceStep
    {
        public Guid Id { get; set; }
        public Guid InstanceId { get; set; }
        public WorkflowInstance Instance { get; set; }
        public Guid StepId { get; set; }
        public string Status { get; set; }
    }
}
