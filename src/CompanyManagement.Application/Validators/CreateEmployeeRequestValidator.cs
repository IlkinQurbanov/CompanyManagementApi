using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.DTOs;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CompanyManagement.Application.Validators;

public class CreateEmployeeRequestValidator : AbstractValidator<CreateEmployeeRequest>
{
    public CreateEmployeeRequestValidator(IAppDbContext db)
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Ad boş ola bilməz.")
            .MaximumLength(50);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Soyad boş ola bilməz.")
            .MaximumLength(50);

        RuleFor(x => x.Age)
            .InclusiveBetween(18, 70).WithMessage("Yaş 18-70 aralığında olmalıdır.");

        RuleFor(x => x.Email)
            .NotEmpty().EmailAddress().WithMessage("Email formatı düzgün deyil.")
            .MaximumLength(150)
            .MustAsync(async (email, ct) =>
                !await db.Employees.AnyAsync(e => e.Email == email, ct))
            .WithMessage("Bu email artıq istifadə olunur.");

        RuleFor(x => x.Salary)
            .GreaterThan(0).WithMessage("Əmək haqqı 0-dan böyük olmalıdır.");

        RuleFor(x => x.DepartmentId).GreaterThan(0);

        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}
