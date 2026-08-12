using CompanyManagement.Application.Abstractions;
using CompanyManagement.Application.DTOs;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CompanyManagement.Application.Validators;

public class CreateDepartmentRequestValidator : AbstractValidator<CreateDepartmentRequest>
{
    public CreateDepartmentRequestValidator(IAppDbContext db)
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Departamentin adı boş ola bilməz.")
            .MaximumLength(100)
            .MustAsync(async (name, ct) =>
                !await db.Departments.AnyAsync(d => d.Name == name, ct))
            .WithMessage("Bu adda departament artıq mövcuddur.");

        RuleFor(x => x.Description).MaximumLength(500);
    }
}
