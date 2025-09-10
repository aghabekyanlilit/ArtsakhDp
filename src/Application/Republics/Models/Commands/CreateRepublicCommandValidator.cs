using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.Republics.Models.Commands;
public class CreateRepublicCommandValidator : AbstractValidator<CreateRepublicCommand>
{
    private readonly IApplicationDbContext _context;

    public CreateRepublicCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.RepublicContents)
            .NotEmpty()
            .WithMessage(ValidationMessage.Required)
            .NotNull()
            .WithMessage(ValidationMessage.Required)
            .Must(rc => rc.All(c => !string.IsNullOrWhiteSpace(c.Name)))
            .WithMessage(ValidationMessage.CannotBeWhitespace);
    }
}
