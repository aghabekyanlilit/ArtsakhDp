using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Republics.Models.Commands;

namespace ArtsakhApp.Application.Republics.Validators;
public class CreateRepublicRequestValidator : AbstractValidator<CreateRepublicCommand>
{
    //public CreateRepublicRequestValidator()
    //{
    //    RuleFor(x => x.Name)
    //        .NotEmpty()
    //        .WithMessage(ValidationMessage.Required)
    //        .NotNull()
    //        .WithMessage(ValidationMessage.Required);
    //}
}
