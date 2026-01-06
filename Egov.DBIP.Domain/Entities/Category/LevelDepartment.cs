namespace Egov.DBIP.Domain.Entities.Category
{
    public class LevelDepartment : BaseEntity
    {
        public string LevelName { get; set; } = string.Empty;
        public int LevelNumber { get; set; }
    }
}
