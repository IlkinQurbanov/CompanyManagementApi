namespace CompanyManagement.Domain.Entities;

/// <summary>Bir ayın ödəniş əməliyyatının başlığı.</summary>
public class PayrollRun
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal TotalAmount { get; set; }
    public int EmployeeCount { get; set; }
    public DateTime ExecutedAt { get; set; }
    public int ExecutedByUserId { get; set; }

    public ICollection<SalaryPayment> Payments { get; set; } = new List<SalaryPayment>();
}
