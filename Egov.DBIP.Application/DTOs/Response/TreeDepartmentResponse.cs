namespace Egov.DBIP.Application.DTOs.Response
{
    public class TreeDepartmentResponse
    {
        public int Id { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public bool IsDeleted { get; set; }
        public List<TreeDepartmentResponse> Children { get; set; } = new();
    }
}
