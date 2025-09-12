using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Helpers;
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
    }

    private bool BeAValidDate(string birthdate)
    {
        return DateTime.TryParse(birthdate, out var dt) && dt <= DateTime.Today;
    }
}
