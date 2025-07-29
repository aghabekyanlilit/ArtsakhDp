using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.LegalPeople.Models.Commands;
public class UpdateLegalPersonCommandValidator : AbstractValidator<UpdateLegalPersonCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateLegalPersonCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.Id)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(200).WithMessage($"{ValidationMessage.MaxLengthPrefix}200");

        RuleFor(x => x.TaxNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(50).WithMessage($"{ValidationMessage.MaxLengthPrefix}50")
            .MustAsync(BeUniqueTaxNumber).WithMessage(ValidationMessage.ShouldBeUnique);

        RuleFor(x => x.OrganizationType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.RegistrationNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.RegistrationDate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BeValidDate).WithMessage(ValidationMessage.InvalidDate);

        RuleFor(x => x.Address)
            .NotNull().WithMessage(ValidationMessage.NotNull)
            .SetValidator(new UpsertAddressCommandValidator(_context));

        RuleFor(x => x.OwnershipPercentage)
            .InclusiveBetween(0, 100).WithMessage(ValidationMessage.OwnershipPercentageRange);

        RuleFor(x => x.LastYearTurnover)
            .GreaterThanOrEqualTo(0).When(x => x.LastYearTurnover.HasValue)
            .WithMessage(ValidationMessage.MustBePositiveOrZero);

        RuleFor(x => x.AssetsValue)
            .GreaterThanOrEqualTo(0).When(x => x.AssetsValue.HasValue)
            .WithMessage(ValidationMessage.MustBePositiveOrZero);

        RuleFor(x => x.BusinessEstimatedValue)
            .GreaterThanOrEqualTo(0).When(x => x.BusinessEstimatedValue.HasValue)
            .WithMessage(ValidationMessage.MustBePositiveOrZero);

        RuleFor(x => x.CoOwners)
             .Must(coOwners =>
                 coOwners == null ||
                 coOwners.Select(c => c.CoOwnerId).Distinct().Count() == coOwners.Count)
             .WithMessage(ValidationMessage.ShouldBeUnique)

             .Must((command, coOwners) =>
                 coOwners == null ||
                 command.OwnershipPercentage + coOwners.Sum(c => c.OwnershipPercentage) <= 100)
             .WithMessage(ValidationMessage.CoOwnersPercentageExceeded)

             .Must((command, coOwners) =>
                 coOwners == null ||
                 command.OwnershipPercentage < 100 || !coOwners.Any())
             .WithMessage(ValidationMessage.CoOwnersShouldBeEmptyIfFullOwnership);
    }

    private bool BeValidDate(string date)
    {
        if (string.IsNullOrWhiteSpace(date))
            return true;

        if (DateTime.TryParse(date, out var parsedDate))
        {
            return parsedDate <= DateTime.UtcNow;
        }

        return false;
    }

    private async Task<bool> BeUniqueTaxNumber(UpdateLegalPersonCommand command, string taxNumber, CancellationToken cancellationToken)
    {
        return !await _context.LegalPeople
            .AnyAsync(lp => lp.TaxNumber == taxNumber && lp.Id != command.Id, cancellationToken);
    }
}
