using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.Republics.Models.Commands;
public class UpdateRepublicCommandValidator : AbstractValidator<UpdateRepublicCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateRepublicCommandValidator(IApplicationDbContext context)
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

