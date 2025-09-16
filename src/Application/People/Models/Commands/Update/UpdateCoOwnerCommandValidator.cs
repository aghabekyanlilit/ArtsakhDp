using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.People.Models.Commands.Update;
public class UpdateCoOwnerCommandValidator : AbstractValidator<UpdateCoOwnerCommand>
{
    private readonly IApplicationDbContext _context;
    //private readonly string? _userId;
    private const int MaxLengthValue = 50;
    public UpdateCoOwnerCommandValidator(IApplicationDbContext context)
    {
        _context = context;
        //_userId = userId;

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
             .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}")
             .Matches(ValidationPattern.NamePattern).WithMessage(ValidationMessage.InvalidNameCharacters);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}")
            .Matches(ValidationPattern.NamePattern).WithMessage(ValidationMessage.InvalidNameCharacters);

        RuleFor(x => x.MiddleName)
           .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
           .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}")
           .Matches(ValidationPattern.NamePattern).WithMessage(ValidationMessage.InvalidNameCharacters);

        RuleFor(x => x.Birthdate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BeAValidDate).WithMessage(ValidationMessage.InvalidDate)
            .Must(AgeHelper.IsAtLeastAge).WithMessage(ValidationMessage.InvalidMinimumAge);

        RuleFor(x => x.Language)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        When(x => x.IsLocalCitizen, () =>
        {
            RuleFor(x => x.SocialCard)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage(ValidationMessage.SocialCardRequiredForLocal)
                .MustAsync((command, socialCard, cancellationToken) =>
                    BeUniqueSocialCard(command.Id, socialCard, cancellationToken))
                .WithMessage(ValidationMessage.SocialCardExists);
        });

        When(x => !x.IsLocalCitizen, () =>
        {
            RuleFor(x => x.SocialCard)
                .MustAsync((command, socialCard, cancellationToken) =>
                    BeEmptyOrSameSocialCard(command.Id, socialCard, cancellationToken))
                .WithMessage(ValidationMessage.SocialCardMustBeUnchangedOrEmptyForNonLocal);
        });
    }

    private bool BeAValidDate(string birthdate)
    {
        return DateTime.TryParse(birthdate, out var dt) && dt <= DateTime.Today;
    }

    private async Task<bool> BeUniqueSocialCard(Guid personId, string socialCard, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(socialCard))
            return true;

        return !await _context.People
            .AsNoTracking()
            .AnyAsync(p => p.SocialCard == socialCard && p.Id != personId, cancellationToken);
    }

    private async Task<bool> BeEmptyOrSameSocialCard(Guid personId, string socialCard, CancellationToken cancellationToken)
    {
        var existingSocialCard = await _context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => p.SocialCard)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(socialCard))
            return true;

        if (socialCard == existingSocialCard)
            return true;

        return false;
    }
}
