using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.Communities.Models.Commands;
public class CreateCommunityCommandValidator : AbstractValidator<CreateCommunityCommand>
{
    private readonly IApplicationDbContext _context;

    public CreateCommunityCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.ProvinceId)
            .NotEmpty()
            .WithMessage(ValidationMessage.NotEmpty)
            .NotNull()
            .WithMessage(ValidationMessage.NotNull);

        RuleFor(x => x.CommunityType)
           .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.CommunityContents)
            .NotEmpty()
            .WithMessage(ValidationMessage.Required)
            .NotNull()
            .WithMessage(ValidationMessage.Required)
            .Must(rc => rc.All(c => !string.IsNullOrWhiteSpace(c.Name)))
            .WithMessage(ValidationMessage.CannotBeWhitespace);
    }
}

