namespace Egov.DBIP.Domain.Entities.Category
{
    public class Department : BaseEntity
    {
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public int? ParentDepartmentId { get; set; }
        public int LevelNumber { get; set; }
    }
}
