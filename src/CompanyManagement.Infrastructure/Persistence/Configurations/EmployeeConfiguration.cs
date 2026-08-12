using CompanyManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyManagement.Infrastructure.Persistence.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.HasKey(e => e.Id);

        builder.Ignore(e => e.FullName);

        builder.Property(e => e.FirstName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.LastName).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Email).IsRequired().HasMaxLength(150);
        builder.Property(e => e.Address).HasMaxLength(300);
        builder.Property(e => e.Note).HasMaxLength(1000);

        // Pul üçün float/double yox, decimal(18,2)
        builder.Property(e => e.Salary).HasColumnType("decimal(18,2)");

        // Email unikallığı yalnız kodda yoxlanmır, bazada da təmin olunur.
        builder.HasIndex(e => e.Email).IsUnique();

        builder.HasOne(e => e.Department)
               .WithMany(d => d.Employees)
               .HasForeignKey(e => e.DepartmentId)
               .OnDelete(DeleteBehavior.Restrict);   // işçisi olan departament silinmir

        builder.HasOne(e => e.User)
               .WithOne()
               .HasForeignKey<Employee>(e => e.UserId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.ToTable(t =>
        {
            // Qoşa dırnaq standartdır; kvadrat mötərizə yalnız SQL Server-də işləyir.
            t.HasCheckConstraint("CK_Employee_Age", "\"Age\" >= 18 AND \"Age\" <= 70");
            t.HasCheckConstraint("CK_Employee_Salary", "\"Salary\" > 0");
        });
    }
}
