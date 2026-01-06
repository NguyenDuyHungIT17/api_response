//using Egov.DBIP.Domain.Entities.Category;
//using Microsoft.EntityFrameworkCore;
//using static Egov.DBIP.Infrastructure.Configuration.CategoryWorkFlow.CategoryConfiguration;

//namespace Egov.DBIP.Infrastructure.Data
//{
//    public class CategoryContext : DbContext
//    {
//        public CategoryContext(DbContextOptions<CategoryContext> options) : base(options)
//        {
//        }
//        public DbSet<LevelDepartment> LevelDepartments { get; set; }
//        public DbSet<Department> Departments { get; set; }

//        protected override void OnModelCreating(ModelBuilder modelBuilder)
//        {
//            modelBuilder.ApplyConfigurationsFromAssembly(typeof(CategoryContext).Assembly);
//        }
//    }
//}
