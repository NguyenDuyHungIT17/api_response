namespace Egov.DBIP.Domain.Entities.Interface
{
    public interface ISoftDelete
    {
        public bool IsDeleted { get; set; }
    }
}
