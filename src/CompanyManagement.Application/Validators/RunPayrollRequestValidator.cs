using CompanyManagement.Application.DTOs;
using FluentValidation;

namespace CompanyManagement.Application.Validators;

public class RunPayrollRequestValidator : AbstractValidator<RunPayrollRequest>
{
    public RunPayrollRequestValidator()
    {
        When(x => x.Month is not null, () =>
            RuleFor(x => x.Month!.Value)
                .InclusiveBetween(1, 12).WithMessage("Ay 1-12 aralığında olmalıdır."));

        When(x => x.Year is not null, () =>
            RuleFor(x => x.Year!.Value)
                .InclusiveBetween(2000, 2100).WithMessage("İl düzgün deyil."));
    }
}
