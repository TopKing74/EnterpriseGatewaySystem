using FluentValidation;
using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Validators;

public class UpdateUserDtoValidator : AbstractValidator<UpdateUserDto>
{
    public UpdateUserDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("FullName is required.")
            .MaximumLength(150).WithMessage("FullName must not exceed 150 characters.")
            .When(x => x.FullName is not null);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(256).WithMessage("Email must not exceed 256 characters.")
            .When(x => x.Email is not null);

        RuleFor(x => x.AccountStatus)
            .IsInEnum().WithMessage("AccountStatus must be a valid enum value (Active=0, Suspended=1).")
            .When(x => x.AccountStatus.HasValue);
    }
}
