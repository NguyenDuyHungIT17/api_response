using System.ComponentModel.DataAnnotations;

namespace Egov.DBIP.Application.DTOs.Request
{
    public class CreateDepartmentRequestDto
    {
        [Required(ErrorMessage = "Mã phòng ban là bắt buộc")]
        [MaxLength(50)]
        public string DepartmentCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tên phòng ban là bắt buộc")]
        [MaxLength(255)]
        public string DepartmentName { get; set; } = string.Empty;
        public int? ParentDepartmentId { get; set; }
    }
}
