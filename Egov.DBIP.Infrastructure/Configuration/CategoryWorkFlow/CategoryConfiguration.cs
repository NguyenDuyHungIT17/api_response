//using Egov.DBIP.Domain.Entities.Category;
//using Microsoft.EntityFrameworkCore;
//using Microsoft.EntityFrameworkCore.Metadata.Builders;

//namespace Egov.DBIP.Infrastructure.Configuration.CategoryWorkFlow
//{
//    public class CategoryConfiguration
//    {
//        public class LevelDepartmentConfiguration : IEntityTypeConfiguration<LevelDepartment>
//        {
//            public void Configure(EntityTypeBuilder<LevelDepartment> builder)
//            {
//                builder.ToTable("LevelDepartments");

//                builder.HasKey(x => x.Id);

//                builder.Property(x => x.LevelName)
//                       .IsRequired()
//                       .HasMaxLength(200);

//                builder.HasIndex(x => x.LevelNumber).IsUnique();
//            }
//        }

//        public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
//        {
//            public void Configure(EntityTypeBuilder<Department> builder)
//            {
//                builder.ToTable("Departments");

//                builder.HasKey(x => x.Id);

//                builder.Property(x => x.DepartmentCode)
//                       .IsRequired()
//                       .HasMaxLength(50);

//                builder.HasIndex(x => x.DepartmentCode).IsUnique();

//                builder.Property(x => x.DepartmentName)
//                       .IsRequired()
//                       .HasMaxLength(200);

//                builder.HasOne<LevelDepartment>()
//                   .WithMany()
//                   .HasForeignKey(d => d.LevelNumber)
//                   .HasPrincipalKey(ld => ld.LevelNumber)
//                   .OnDelete(DeleteBehavior.Restrict);
//            }
//        }

//        public class TreeDepartmentConfiguration : IEntityTypeConfiguration<TreeDepartment>
//        {
//            public void Configure(EntityTypeBuilder<TreeDepartment> builder)
//            {
//                builder.ToTable("TreeDepartments");

//                builder.HasKey(x =>x.Id);

//                builder.Property(x => x.AncestorId).IsRequired();

//                builder.Property(x => x.DescendantId).IsRequired();

//                builder.Property(x => x.TreeLevel).IsRequired();
//            }
//        }

//    }
//}
