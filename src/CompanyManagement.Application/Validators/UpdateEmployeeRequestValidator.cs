using CompanyManagement.Application.DTOs;
using FluentValidation;

namespace CompanyManagement.Application.Validators;

public class UpdateEmployeeRequestValidator : AbstractValidator<UpdateEmployeeRequest>
{
    public UpdateEmployeeRequestValidator()
    {
        // Yalnız göndərilən sahələr yoxlanılır - null "dəyişmə" deməkdir.
        When(x => x.FirstName is not null, () =>
            RuleFor(x => x.FirstName).NotEmpty().MaximumLength(50));

        When(x => x.LastName is not null, () =>
            RuleFor(x => x.LastName).NotEmpty().MaximumLength(50));

        When(x => x.Age is not null, () =>
            RuleFor(x => x.Age!.Value)
                .InclusiveBetween(18, 70).WithMessage("Yaş 18-70 aralığında olmalıdır."));

        When(x => x.Email is not null, () =>
            RuleFor(x => x.Email)
                .NotEmpty().EmailAddress().WithMessage("Email formatı düzgün deyil.")
                .MaximumLength(150));

        When(x => x.Salary is not null, () =>
            RuleFor(x => x.Salary!.Value)
                .GreaterThan(0).WithMessage("Əmək haqqı 0-dan böyük olmalıdır."));

        RuleFor(x => x.Address).MaximumLength(300);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}
