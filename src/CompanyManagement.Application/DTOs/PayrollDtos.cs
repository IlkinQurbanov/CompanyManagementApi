using System.ComponentModel.DataAnnotations;

namespace CompanyManagement.Application.DTOs;

/// <summary>Boş göndərilsə cari ay üzrə ödəniş aparılır.</summary>
public record RunPayrollRequest(
    [Range(2000, 2100, ErrorMessage = "İl düzgün deyil.")]
    int? Year,

    [Range(1, 12, ErrorMessage = "Ay 1-12 aralığında olmalıdır.")]
    int? Month);

public class PayrollRunDto
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal TotalAmount { get; set; }
    public int EmployeeCount { get; set; }
    public DateTime ExecutedAt { get; set; }
    public int ExecutedByUserId { get; set; }
}

public class SalaryPaymentDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeFullName { get; set; } = null!;
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; }
}
