using CompanyManagement.Application.DTOs;

namespace CompanyManagement.Application.Abstractions;

public interface IDepartmentService
{
    Task<IReadOnlyList<DepartmentDto>> GetAllAsync(CancellationToken ct);
    Task<DepartmentDto> GetByIdAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(int departmentId, CancellationToken ct);
    Task<DepartmentDto> CreateAsync(CreateDepartmentRequest request, CancellationToken ct);
    Task<DepartmentDto> UpdateAsync(int id, UpdateDepartmentRequest request, CancellationToken ct);
    Task DeactivateAsync(int id, CancellationToken ct);
}
