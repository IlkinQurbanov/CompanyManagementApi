using CompanyManagement.Application.Common;
using CompanyManagement.Application.DTOs;

namespace CompanyManagement.Application.Abstractions;

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> GetPagedAsync(EmployeeQueryParameters parameters, CancellationToken ct);
    Task<EmployeeDto> GetByIdAsync(int id, CancellationToken ct);
    Task<EmployeeDto> GetMeAsync(CancellationToken ct);
    Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken ct);
    Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken ct);
    Task<EmployeeDto> ChangeStatusAsync(int id, bool isActive, CancellationToken ct);
}
