using Egov.DBIP.Domain.Entities.Interface;

namespace Egov.DBIP.Domain.Entities
{
    public abstract class BaseEntity : IEntity,IAuditable,ISoftDelete
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
        public bool IsDeleted { get; set; } = false;
    }
}
