using System.ComponentModel.DataAnnotations;

namespace CompanyManagement.Application.DTOs;

public record CreateDepartmentRequest(
    [Required(ErrorMessage = "Departamentin adı boş ola bilməz.")]
    [MaxLength(100, ErrorMessage = "Uzunluq 100 simvoldan çox ola bilməz.")]
    string Name,

    [MaxLength(500, ErrorMessage = "Uzunluq 500 simvoldan çox ola bilməz.")]
    string? Description);

// null = sahə dəyişmir, ona görə heç biri Required deyil.
public record UpdateDepartmentRequest(
    [MaxLength(100, ErrorMessage = "Uzunluq 100 simvoldan çox ola bilməz.")]
    string? Name,

    [MaxLength(500, ErrorMessage = "Uzunluq 500 simvoldan çox ola bilməz.")]
    string? Description);

public class DepartmentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int EmployeeCount { get; set; }
}
