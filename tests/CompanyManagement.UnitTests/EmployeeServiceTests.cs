using AutoMapper;
using CompanyManagement.Application.DTOs;
using CompanyManagement.Application.Mapping;
using CompanyManagement.Application.Services;
using CompanyManagement.Domain.Entities;
using CompanyManagement.Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CompanyManagement.UnitTests;

public class EmployeeServiceTests
{
    private static EmployeeService CreateService(TestDb db, FakeCurrentUser user)
        => new(db.Context, TestSetup.Mapper(), user,
            new FakeAuthorizationService(), NullLogger<EmployeeService>.Instance);

    private static async Task<(Department It, Department Hr)> SeedDepartmentsAsync(TestDb db)
    {
        var it = new Department { Name = "IT", CreatedAt = DateTime.UtcNow };
        var hr = new Department { Name = "HR", CreatedAt = DateTime.UtcNow };
        db.Context.Departments.AddRange(it, hr);
        await db.Context.SaveChangesAsync();
        return (it, hr);
    }

    private static Employee NewEmployee(int departmentId, string email)
        => new()
        {
            FirstName = email.Split('@')[0],
            LastName = "Test",
            Age = 30,
            Email = email,
            Salary = 1000,
            DepartmentId = departmentId
        };

    [Fact]
    public async Task Rehber_oz_departamentine_isci_elave_ede_bilir()
    {
        await using var db = TestDb.Create();
        var (it, _) = await SeedDepartmentsAsync(db);

        var service = CreateService(db, FakeCurrentUser.Manager(5, it.Id));

        var created = await service.CreateAsync(new CreateEmployeeRequest(
            "Aysel", "Məmmədova", 28, "aysel@company.local", null, 1800, null, it.Id), default);

        Assert.Equal("Aysel Məmmədova", created.FullName);
        Assert.Equal("IT", created.DepartmentName);
        Assert.True(created.IsActive);
    }

    [Fact]
    public async Task Rehber_basqa_departamente_isci_elave_ede_bilmir()
    {
        await using var db = TestDb.Create();
        var (it, hr) = await SeedDepartmentsAsync(db);

        var service = CreateService(db, FakeCurrentUser.Manager(5, it.Id));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.CreateAsync(
            new CreateEmployeeRequest("Nigar", "Əliyeva", 30, "nigar@company.local",
                null, 2000, null, hr.Id), default));
    }

    [Fact]
    public async Task Rehber_yalniz_oz_departamentinin_iscilerini_gorur()
    {
        await using var db = TestDb.Create();
        var (it, hr) = await SeedDepartmentsAsync(db);

        db.Context.Employees.AddRange(
            NewEmployee(it.Id, "a@c.local"),
            NewEmployee(it.Id, "b@c.local"),
            NewEmployee(hr.Id, "c@c.local"));
        await db.Context.SaveChangesAsync();

        var managerView = await CreateService(db, FakeCurrentUser.Manager(5, it.Id))
            .GetPagedAsync(new EmployeeQueryParameters(), default);

        var adminView = await CreateService(db, FakeCurrentUser.Admin())
            .GetPagedAsync(new EmployeeQueryParameters(), default);

        Assert.Equal(2, managerView.TotalCount);
        Assert.Equal(3, adminView.TotalCount);
    }

    [Fact]
    public async Task Tekrar_email_ile_isci_elave_edilmir()
    {
        await using var db = TestDb.Create();
        var (it, _) = await SeedDepartmentsAsync(db);

        var service = CreateService(db, FakeCurrentUser.Admin());
        var request = new CreateEmployeeRequest(
            "Elvin", "Quliyev", 33, "elvin@company.local", null, 2200, null, it.Id);

        await service.CreateAsync(request, default);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(request, default));
    }

    [Fact]
    public async Task Deaktiv_etme_qeydi_silmir()
    {
        await using var db = TestDb.Create();
        var (it, _) = await SeedDepartmentsAsync(db);

        var service = CreateService(db, FakeCurrentUser.Admin());
        var created = await service.CreateAsync(new CreateEmployeeRequest(
            "Rəşad", "Həsənov", 40, "resad@company.local", null, 3000, null, it.Id), default);

        var result = await service.ChangeStatusAsync(created.Id, false, default);

        Assert.False(result.IsActive);
        Assert.NotNull(await db.Context.Employees.FindAsync(created.Id));
    }

    [Fact]
    public async Task Update_yalniz_gonderilen_saheleri_deyisir()
    {
        await using var db = TestDb.Create();
        var (it, _) = await SeedDepartmentsAsync(db);

        var service = CreateService(db, FakeCurrentUser.Admin());
        var created = await service.CreateAsync(new CreateEmployeeRequest(
            "Leyla", "Kərimova", 29, "leyla@company.local", "Bakı", 2500, "qeyd", it.Id), default);

        var updated = await service.UpdateAsync(created.Id,
            new UpdateEmployeeRequest(null, null, null, null, null, 3200, null, null), default);

        Assert.Equal(3200, updated.Salary);
        Assert.Equal("Leyla Kərimova", updated.FullName);   // toxunulmayıb
        Assert.Equal("Bakı", updated.Address);              // toxunulmayıb
        Assert.Equal("qeyd", updated.Note);                 // toxunulmayıb
    }

    [Fact]
    public async Task Olmayan_isci_ucun_not_found_qaytarilir()
    {
        await using var db = TestDb.Create();
        await SeedDepartmentsAsync(db);

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService(db, FakeCurrentUser.Admin()).GetByIdAsync(999, default));
    }

    /// <summary>
    /// Mapping səhvlərini tətbiqi işə salmadan tutur.
    /// </summary>
    [Fact]
    public void Mapping_configuration_is_valid()
    {
        var config = new MapperConfiguration(cfg => cfg.AddMaps(typeof(EmployeeProfile).Assembly));
        config.AssertConfigurationIsValid();
    }
}
