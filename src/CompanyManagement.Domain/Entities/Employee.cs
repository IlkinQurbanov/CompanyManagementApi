namespace CompanyManagement.Domain.Entities;

public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = null!;     // required
    public string LastName { get; set; } = null!;      // required
    public int Age { get; set; }                       // required
    public string Email { get; set; } = null!;         // required, unikal
    public string? Address { get; set; }               // optional
    public decimal Salary { get; set; }                // required
    public string? Note { get; set; }                  // optional (əlavə məlumat)

    // Rəhbər yalnız statusu dəyişir, qeydi silmir — ödəniş tarixçəsi qorunur.
    public bool IsActive { get; set; } = true;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public int? UserId { get; set; }                   // login hesabı (ola da bilər, olmaya da)
    public AppUser? User { get; set; }

    public ICollection<SalaryPayment> Payments { get; set; } = new List<SalaryPayment>();

    public string FullName => $"{FirstName} {LastName}";
}
