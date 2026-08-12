using CompanyManagement.Application.DTOs;

namespace CompanyManagement.Application.Abstractions;

public interface IPayrollService
{
    Task<PayrollRunDto> ExecuteMonthlyPayrollAsync(int year, int month, CancellationToken ct);
    Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(int? year, CancellationToken ct);
    Task<IReadOnlyList<SalaryPaymentDto>> GetPaymentsAsync(int payrollRunId, CancellationToken ct);
}
