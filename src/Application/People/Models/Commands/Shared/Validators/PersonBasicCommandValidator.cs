using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonBasicCommandValidator : AbstractValidator<PersonBasicCommand>
{
    private readonly IApplicationDbContext _context;
    //private readonly string? _userId;
    private const int MaxLengthValue = 50;
    private const int MinimumAge = 10;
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
            .Must(BeAtLeastMinimumAge).WithMessage(ValidationMessage.InvalidMinimumAge);

        RuleFor(x => x.Language)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);
    }

    private bool BeAValidDate(string birthdate)
    {
        return DateTime.TryParse(birthdate, out var dt) && dt <= DateTime.Today;
    }

    private bool BeAtLeastMinimumAge(string birthdate)
    {
        if (!DateTime.TryParse(birthdate, out var dt))
            return false;

        var today = DateTime.Today;
        int years = today.Year - dt.Year;
        int months = today.Month - dt.Month;
        int days = today.Day - dt.Day;

        if (days < 0)
        {
            months--;
            days += DateTime.DaysInMonth(today.Year, today.Month - 1);
        }

        if (months < 0)
        {
            years--;
            months += 12;
        }

        return years > MinimumAge || (years == MinimumAge && months >= 0);
    }
}
