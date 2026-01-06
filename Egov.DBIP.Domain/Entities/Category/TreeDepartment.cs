namespace Egov.DBIP.Domain.Entities.Category
{
    public class TreeDepartment : BaseEntity
    {
        public int AncestorId { get; set; }
        public int DescendantId { get; set; }
        public int TreeLevel { get; set; }
    }
}
