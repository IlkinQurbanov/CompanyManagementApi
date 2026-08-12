using CompanyManagement.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CompanyManagement.Application.Abstractions;

/// <summary>
/// Application qatı konkret DbContext-i deyil, bu interfeysi görür.
/// Belə olanda asılılıq istiqaməti pozulmur (Infrastructure -> Application).
/// </summary>
public interface IAppDbContext
{
    DbSet<Department> Departments { get; }
    DbSet<Employee> Employees { get; }
    DbSet<AppUser> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<PasswordHistory> PasswordHistory { get; }
    DbSet<PayrollRun> PayrollRuns { get; }
    DbSet<SalaryPayment> SalaryPayments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
