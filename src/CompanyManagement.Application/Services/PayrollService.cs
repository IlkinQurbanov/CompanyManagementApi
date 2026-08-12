using AutoMapper;
using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.DTOs;
using CompanyManagement.Domain.Entities;
using CompanyManagement.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CompanyManagement.Application.Services;

public class PayrollService : IPayrollService
{
    private readonly IAppDbContext _db;
    private readonly IMapper _mapper;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<PayrollService> _logger;

    public PayrollService(
        IAppDbContext db,
        IMapper mapper,
        ICurrentUser currentUser,
        ILogger<PayrollService> logger)
    {
        _db = db;
        _mapper = mapper;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<PayrollRunDto> ExecuteMonthlyPayrollAsync(
        int year, int month, CancellationToken ct)
    {
        if (month is < 1 or > 12)
            throw new ValidationException("Ay 1-12 aralığında olmalıdır.");

        // Gələcək ay üçün ödəniş edilə bilməz.
        var now = DateTime.UtcNow;
        if (year > now.Year || (year == now.Year && month > now.Month))
            throw new ValidationException("Gələcək ay üçün ödəniş aparmaq olmaz.");

        // 1-ci səviyyə: istifadəçiyə aydın mesaj qaytarmaq üçün kod yoxlaması.
        if (await _db.PayrollRuns.AnyAsync(r => r.Year == year && r.Month == month, ct))
            throw new ConflictException($"{month:00}/{year} ayı üzrə ödəniş artıq icra olunub.");

        var employees = await _db.Employees
            .AsNoTracking()
            .Where(e => e.IsActive)
            .Select(e => new { e.Id, e.Salary })
            .ToListAsync(ct);

        if (employees.Count == 0)
            throw new ValidationException("Ödəniş üçün aktiv işçi tapılmadı.");

        await using var transaction = await _db.BeginTransactionAsync(ct);

        try
        {
            var run = new PayrollRun
            {
                Year = year,
                Month = month,
                EmployeeCount = employees.Count,
                TotalAmount = employees.Sum(e => e.Salary),
                ExecutedAt = DateTime.UtcNow,
                ExecutedByUserId = _currentUser.UserId
            };

            run.Payments = employees.Select(e => new SalaryPayment
            {
                EmployeeId = e.Id,
                Year = year,
                Month = month,
                Amount = e.Salary,          // ödəniş anındakı maaş dondurulur
                PaidAt = DateTime.UtcNow
            }).ToList();

            _db.PayrollRuns.Add(run);
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            _logger.LogInformation(
                "Maaş ödənişi icra olundu. Dövr: {Month}/{Year}, İşçi: {Count}, " +
                "Məbləğ: {Total}, Admin: {UserId}",
                month, year, run.EmployeeCount, run.TotalAmount, _currentUser.UserId);

            return _mapper.Map<PayrollRunDto>(run);
        }
        // 2-ci səviyyə: unikal indeks. Paralel iki sorğu kod yoxlamasından keçsə belə,
        // bazaya yalnız biri yaza bilər.
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            await transaction.RollbackAsync(ct);
            _logger.LogWarning(ex, "Təkrar ödəniş cəhdi. Dövr: {Month}/{Year}", month, year);
            throw new ConflictException("Bu ay üçün ödəniş paralel sorğu ilə artıq icra olunub.");
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<IReadOnlyList<PayrollRunDto>> GetRunsAsync(int? year, CancellationToken ct)
    {
        var query = _db.PayrollRuns.AsNoTracking().AsQueryable();

        if (year.HasValue)
            query = query.Where(r => r.Year == year.Value);

        var runs = await query
            .OrderByDescending(r => r.Year).ThenByDescending(r => r.Month)
            .ToListAsync(ct);

        return _mapper.Map<List<PayrollRunDto>>(runs);
    }

    public async Task<IReadOnlyList<SalaryPaymentDto>> GetPaymentsAsync(
        int payrollRunId, CancellationToken ct)
    {
        if (!await _db.PayrollRuns.AnyAsync(r => r.Id == payrollRunId, ct))
            throw new NotFoundException("Ödəniş qeydi tapılmadı.");

        var payments = await _db.SalaryPayments
            .AsNoTracking()
            .Include(p => p.Employee)
            .Where(p => p.PayrollRunId == payrollRunId)
            .OrderBy(p => p.Employee.LastName)
            .ToListAsync(ct);

        return _mapper.Map<List<SalaryPaymentDto>>(payments);
    }

    /// <summary>
    /// Unikal indeks pozuntusu. SQL Server: 2601 / 2627.
    /// Provayderdən asılı qalmamaq üçün əvvəlcə "Number" xassəsinə,
    /// sonra mesajın özünə baxılır (SQLite ilə testlərdə də işləyir).
    /// </summary>
    private static bool IsUniqueViolation(DbUpdateException ex)
    {
        var inner = ex.InnerException;
        if (inner is null) return false;

        var numberProperty = inner.GetType().GetProperty("Number");
        if (numberProperty?.GetValue(inner) is int number)
            return number is 2601 or 2627 or 19;   // 19 = SQLite constraint violation

        return inner.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase)
               || inner.Message.Contains("duplicate", StringComparison.OrdinalIgnoreCase);
    }
}
