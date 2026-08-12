namespace CompanyManagement.Domain.Entities;

/// <summary>Hər işçiyə düşən ödəniş sətri.</summary>
public class SalaryPayment
{
    public int Id { get; set; }
    public int PayrollRunId { get; set; }
    public PayrollRun PayrollRun { get; set; } = null!;
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public int Year { get; set; }
    public int Month { get; set; }

    // Ödəniş anındakı maaşın kopyası — sonrakı maaş dəyişikliyi tarixçəni pozmamalıdır.
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; }
}
