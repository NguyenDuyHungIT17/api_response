namespace Egov.DBIP.Domain.Entities.DynamicWorkFlow
{
    public class WorkflowHistory
    {
        public Guid Id { get; set; }
        public Guid InstanceId { get; set; }
        public Guid StepId { get; set; }
        public string Actor { get; set; }
        public string Action { get; set; }
        public string? Comment { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
