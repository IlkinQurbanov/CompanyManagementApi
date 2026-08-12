using CompanyManagement.Application.Services;
using CompanyManagement.Domain.Entities;
using CompanyManagement.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CompanyManagement.UnitTests;

public class PayrollServiceTests
{
    private static PayrollService CreateService(TestDb db)
        => new(db.Context, TestSetup.Mapper(), FakeCurrentUser.Admin(),
            NullLogger<PayrollService>.Instance);

    private static Department SeedDepartment(TestDb db)
    {
        var department = new Department { Name = "IT", CreatedAt = DateTime.UtcNow };
        db.Context.Departments.Add(department);
        return department;
    }

    private static Employee NewEmployee(Department department, string email, decimal salary, bool isActive)
        => new()
        {
            FirstName = "Test",
            LastName = email.Split('@')[0],
            Age = 30,
            Email = email,
            Salary = salary,
            IsActive = isActive,
            Department = department
        };

    [Fact]
    public async Task Payroll_ikinci_defe_icra_edilende_conflict_verir()
    {
        await using var db = TestDb.Create();
        var department = SeedDepartment(db);
        db.Context.Employees.Add(NewEmployee(department, "a@company.local", 1000, true));
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);
        await service.ExecuteMonthlyPayrollAsync(2026, 2, default);

        await Assert.ThrowsAsync<ConflictException>(
            () => service.ExecuteMonthlyPayrollAsync(2026, 2, default));
    }

    [Fact]
    public async Task Payroll_deaktiv_isciye_odenis_etmir()
    {
        await using var db = TestDb.Create();
        var department = SeedDepartment(db);
        db.Context.Employees.AddRange(
            NewEmployee(department, "aktiv@company.local", 1000, true),
            NewEmployee(department, "deaktiv@company.local", 900, false));
        await db.Context.SaveChangesAsync();

        var result = await CreateService(db).ExecuteMonthlyPayrollAsync(2026, 2, default);

        Assert.Equal(1, result.EmployeeCount);
        Assert.Equal(1000, result.TotalAmount);
    }

    [Fact]
    public async Task Payroll_odenis_anindaki_maasi_dondurur()
    {
        await using var db = TestDb.Create();
        var department = SeedDepartment(db);
        var employee = NewEmployee(department, "b@company.local", 1500, true);
        db.Context.Employees.Add(employee);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);
        var run = await service.ExecuteMonthlyPayrollAsync(2026, 2, default);

        // Ödənişdən sonra maaş artırılır
        employee.Salary = 2500;
        await db.Context.SaveChangesAsync();

        var payments = await service.GetPaymentsAsync(run.Id, default);

        Assert.Single(payments);
        Assert.Equal(1500, payments[0].Amount);   // keçmiş ödəniş dəyişməyib
    }

    [Fact]
    public async Task Payroll_gelecek_ay_ucun_icra_edilmir()
    {
        await using var db = TestDb.Create();
        var department = SeedDepartment(db);
        db.Context.Employees.Add(NewEmployee(department, "c@company.local", 1000, true));
        await db.Context.SaveChangesAsync();

        var future = DateTime.UtcNow.AddMonths(2);

        await Assert.ThrowsAsync<ValidationException>(
            () => CreateService(db).ExecuteMonthlyPayrollAsync(future.Year, future.Month, default));
    }

    [Fact]
    public async Task Payroll_aktiv_isci_yoxdursa_validation_xetasi_verir()
    {
        await using var db = TestDb.Create();
        SeedDepartment(db);
        await db.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<ValidationException>(
            () => CreateService(db).ExecuteMonthlyPayrollAsync(2026, 1, default));
    }

    [Fact]
    public async Task Baza_seviyyesinde_bir_isciye_eyni_ay_ucun_iki_odenis_yazila_bilmir()
    {
        // Kod səviyyəsindəki yoxlamanı yan keçib birbaşa bazaya yazmağa çalışırıq:
        // unikal indeks olmasa, bu sətir problemsiz düşərdi.
        await using var db = TestDb.Create();
        var department = SeedDepartment(db);
        var employee = NewEmployee(department, "d@company.local", 1000, true);
        db.Context.Employees.Add(employee);
        await db.Context.SaveChangesAsync();

        var run = await CreateService(db).ExecuteMonthlyPayrollAsync(2026, 2, default);

        db.Context.SalaryPayments.Add(new SalaryPayment
        {
            PayrollRunId = run.Id,
            EmployeeId = employee.Id,
            Year = 2026,
            Month = 2,
            Amount = 1000,
            PaidAt = DateTime.UtcNow
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task Payroll_yanlis_ay_qebul_etmir()
    {
        await using var db = TestDb.Create();
        await Assert.ThrowsAsync<ValidationException>(
            () => CreateService(db).ExecuteMonthlyPayrollAsync(2026, 13, default));
    }
}
