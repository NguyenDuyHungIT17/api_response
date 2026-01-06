namespace Egov.DBIP.Domain.Entities.DynamicWorkFlow
{
    public class WorkflowDefinition
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public ICollection<WorkflowStep> Steps { get; set; } = new List<WorkflowStep>();

    }
}
