using CompanyManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CompanyManagement.Infrastructure.Persistence.Configurations;

public class PasswordHistoryConfiguration : IEntityTypeConfiguration<PasswordHistory>
{
    public void Configure(EntityTypeBuilder<PasswordHistory> builder)
    {
        builder.ToTable("PasswordHistory");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.PasswordHash).IsRequired().HasMaxLength(200);

        builder.HasIndex(h => new { h.UserId, h.CreatedAt });
    }
}
