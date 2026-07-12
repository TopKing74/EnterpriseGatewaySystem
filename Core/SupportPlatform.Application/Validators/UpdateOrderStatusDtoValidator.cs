using FluentValidation;
using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Validators;

public class UpdateOrderStatusDtoValidator : AbstractValidator<UpdateOrderStatusDto>
{
    public UpdateOrderStatusDtoValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("OrderStatus must be a valid value (Pending=0, Completed=1, Cancelled=2).");
    }
}
