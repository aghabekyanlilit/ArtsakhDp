using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.Republics.Models.Commands;

namespace ArtsakhApp.Application.Republics.Validators;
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
            .WithMessage(ValidationMessage.Required);
    }
}
