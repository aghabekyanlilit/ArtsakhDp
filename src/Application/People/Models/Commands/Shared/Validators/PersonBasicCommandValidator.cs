using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonBasicCommandValidator : AbstractValidator<PersonBasicCommand>
{
    private readonly IApplicationDbContext _context;
    //private readonly string? _userId;
    private const int MaxLengthValue = 50;
    public PersonBasicCommandValidator(IApplicationDbContext context)
    {
        _context = context;
        //_userId = userId;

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
                //.MustAsync(BeUniqueSocialCard).WithMessage(ValidationMessage.SocialCardExists);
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

    //private async Task<bool> BeUniqueSocialCard(string socialCard, CancellationToken cancellationToken)
    //{
    //    Guid? personId = null;

    //    if (!string.IsNullOrEmpty(_userId))
    //    {
    //        personId = await _context.Users
    //            .AsNoTracking()
    //            .Where(x => x.Id == _userId)
    //            .Select(x => x.PersonId)
    //            .FirstOrDefaultAsync(cancellationToken);

    //        if (personId == null)
    //        {
    //            personId = Guid.Empty;
    //        }
    //    }

    //    return !await _context.People
    //        .AsNoTracking()
    //        .AnyAsync(p =>
    //            p.SocialCard == socialCard &&
    //            (personId == null || p.Id != personId.Value),
    //            cancellationToken);
    //}
}
