using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Egov.DBIP.Domain.Entities.DynamicWorkFlow
{
    public class WorkflowStep
    {
        public Guid Id { get; set; }
        public Guid StepRootId { get; set; } = Guid.NewGuid();
        public Guid WorkflowDefinitionRootId { get; set; }
        public int Order { get; set; }
        public string StepType { get; set; }
        public string? ConditionExpression { get; set; }
        public int NextStepIfTrue { get; set; }
        public int? NextStepIfFalse { get; set; }

    }
}
