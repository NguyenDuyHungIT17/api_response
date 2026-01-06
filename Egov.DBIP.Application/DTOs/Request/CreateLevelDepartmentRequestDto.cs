using System.ComponentModel.DataAnnotations;

namespace Egov.DBIP.Application.DTOs.Request
{
    public class CreateLevelDepartmentRequestDto
    {
        [Required(ErrorMessage = "Tên level không được để trống")]
        [MaxLength(50, ErrorMessage = "Tên level không được vượt quá 50 ký tự")]
        public string LevelName { get; set; }

        [Required(ErrorMessage = "Cấp bậc không được để trống")]
        public int LevelNumber { get; set; }
    }
}
