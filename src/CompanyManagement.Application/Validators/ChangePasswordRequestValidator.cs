using CompanyManagement.Application.DTOs;
using FluentValidation;

namespace CompanyManagement.Application.Validators;

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8).WithMessage("Şifrə ən azı 8 simvol olmalıdır.")
            .MaximumLength(72).WithMessage("Şifrə 72 simvoldan uzun ola bilməz.")
            .Matches("[A-Z]").WithMessage("Ən azı bir böyük hərf olmalıdır.")
            .Matches("[a-z]").WithMessage("Ən azı bir kiçik hərf olmalıdır.")
            .Matches("[0-9]").WithMessage("Ən azı bir rəqəm olmalıdır.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Ən azı bir xüsusi simvol olmalıdır.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("Şifrələr uyğun gəlmir.");
    }
}
