namespace Egov.DBIP.Application.DTOs.Response
{
    public class DepartmentResponse
    {
        public int Id { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public int? ParentDepartmentId { get; set; }
        public int LevelNumber { get; set; }
        public bool IsDeleted { get; set; }

    }
}
