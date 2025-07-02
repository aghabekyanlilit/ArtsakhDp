using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.People.Models.Commands;
public class PersonBasicCommandValidator : AbstractValidator<PersonBasicCommand>
{
    private readonly IApplicationDbContext _context;
    private const int MaxLengthValue = 50;
    public PersonBasicCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.Firstname)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
             .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.Lastname)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.Middlename)
           .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
           .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.Birthdate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BeAValidDate).WithMessage(ValidationMessage.InvalidDateFormat);

        RuleFor(x => x.Language)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        When(x => x.IsLocalCitizen, () =>
        {
            RuleFor(x => x.SocialCard)
                .NotEmpty().WithMessage(ValidationMessage.SocialCardRequiredForLocal)
                .Matches(ValidationPattern.SocialCard).WithMessage(ValidationMessage.InvalidSocialCard);
        });

        When(x => !x.IsLocalCitizen, () =>
        {
            RuleFor(x => x.SocialCard)
                .Empty()
                .WithMessage(ValidationMessage.SocialCardMustBeEmptyForNonLocal);
        });
    }

    private bool BeAValidDate(string birthdate)
    {
        return DateTime.TryParse(birthdate, out var dt) && dt <= DateTime.Today;
    }

    //private async Task<bool> BeUniqueSocialCard(PersonBasicCommand command, string socialCard, CancellationToken cancellationToken)
    //{
    //    if (string.IsNullOrWhiteSpace(socialCard))
    //        return true;

    //    return !await _context.People
    //        .AnyAsync(p =>
    //            p.SocialCard == socialCard &&
    //            (command.Id == null || p.Id != command.Id.Value),
    //            cancellationToken);
    //}
}
