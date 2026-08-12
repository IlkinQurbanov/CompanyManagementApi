using System.ComponentModel.DataAnnotations;

namespace CompanyManagement.Application.DTOs;

public record CreateEmployeeRequest(
    [Required(ErrorMessage = "Ad boş ola bilməz.")]
    [MaxLength(50, ErrorMessage = "Uzunluq 50 simvoldan çox ola bilməz.")]
    string FirstName,

    [Required(ErrorMessage = "Soyad boş ola bilməz.")]
    [MaxLength(50, ErrorMessage = "Uzunluq 50 simvoldan çox ola bilməz.")]
    string LastName,

    [Range(18, 70, ErrorMessage = "Yaş 18-70 aralığında olmalıdır.")]
    int Age,

    [Required(ErrorMessage = "Email boş ola bilməz.")]
    [EmailAddress(ErrorMessage = "Email formatı düzgün deyil.")]
    [MaxLength(150, ErrorMessage = "Uzunluq 150 simvoldan çox ola bilməz.")]
    string Email,

    [MaxLength(300, ErrorMessage = "Uzunluq 300 simvoldan çox ola bilməz.")]
    string? Address,

    [Range(0.01, 9999999999999999.99, ErrorMessage = "Əmək haqqı 0-dan böyük olmalıdır.")]
    decimal Salary,

    [MaxLength(1000, ErrorMessage = "Uzunluq 1000 simvoldan çox ola bilməz.")]
    string? Note,

    [Range(1, int.MaxValue, ErrorMessage = "Departament seçilməyib.")]
    int DepartmentId);

/// <summary>Yalnız göndərilən sahələr dəyişir (null olanlar toxunulmur).</summary>
public record UpdateEmployeeRequest(
    [MaxLength(50, ErrorMessage = "Uzunluq 50 simvoldan çox ola bilməz.")]
    string? FirstName,

    [MaxLength(50, ErrorMessage = "Uzunluq 50 simvoldan çox ola bilməz.")]
    string? LastName,

    [Range(18, 70, ErrorMessage = "Yaş 18-70 aralığında olmalıdır.")]
    int? Age,

    [EmailAddress(ErrorMessage = "Email formatı düzgün deyil.")]
    [MaxLength(150, ErrorMessage = "Uzunluq 150 simvoldan çox ola bilməz.")]
    string? Email,

    [MaxLength(300, ErrorMessage = "Uzunluq 300 simvoldan çox ola bilməz.")]
    string? Address,

    [Range(0.01, 9999999999999999.99, ErrorMessage = "Əmək haqqı 0-dan böyük olmalıdır.")]
    decimal? Salary,

    [MaxLength(1000, ErrorMessage = "Uzunluq 1000 simvoldan çox ola bilməz.")]
    string? Note,

    [Range(1, int.MaxValue, ErrorMessage = "Departament seçilməyib.")]
    int? DepartmentId);

public record ChangeEmployeeStatusRequest(bool IsActive);

public class EmployeeDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public int Age { get; set; }
    public string Email { get; set; } = null!;
    public string? Address { get; set; }
    public decimal Salary { get; set; }
    public string? Note { get; set; }
    public bool IsActive { get; set; }
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = null!;
}

public class EmployeeQueryParameters
{
    private const int MaxPageSize = 100;
    private int _pageSize = 20;

    [Range(1, int.MaxValue, ErrorMessage = "Səhifə nömrəsi 1-dən kiçik ola bilməz.")]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize, ErrorMessage = "Səhifə ölçüsü 1-100 aralığında olmalıdır.")]
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value is < 1 or > MaxPageSize ? MaxPageSize : value;
    }

    [MaxLength(150, ErrorMessage = "Uzunluq 150 simvoldan çox ola bilməz.")]
    public string? Search { get; set; }

    public int? DepartmentId { get; set; }
    public bool? IsActive { get; set; }
}
