using CompanyManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyManagement.Infrastructure.Persistence.Configurations;

public class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");

        // Bir ay üçün yalnız bir ödəniş əməliyyatı ola bilər.
        builder.HasIndex(x => new { x.Year, x.Month }).IsUnique();
    }
}

public class SalaryPaymentConfiguration : IEntityTypeConfiguration<SalaryPayment>
{
    public void Configure(EntityTypeBuilder<SalaryPayment> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Amount).HasColumnType("decimal(18,2)");

        // Ən vacib sətir: bir işçi bir ay üçün yalnız bir dəfə ödəniş ala bilər.
        // Kodda yoxlamaq kifayət deyil - paralel iki sorğu ikisi də yoxlamadan keçə bilər.
        builder.HasIndex(x => new { x.EmployeeId, x.Year, x.Month }).IsUnique();

        builder.HasOne(x => x.PayrollRun)
            .WithMany(r => r.Payments)
            .HasForeignKey(x => x.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Employee)
            .WithMany(e => e.Payments)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);   // ödəniş tarixçəsi qorunur
    }
}
