using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.AssetCoOwnerships.Models.Commands;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.LegalPeople.Models.Commands;
public class CreateLegalPersonCommandValidator : AbstractValidator<CreateLegalPersonCommand>
{
    private readonly IApplicationDbContext _context;

    public CreateLegalPersonCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(200).WithMessage($"{ValidationMessage.MaxLengthPrefix}200");

        RuleFor(x => x.TaxNumber)
            .Length(8).WithMessage(ValidationMessage.InvalidLength)
            .MustAsync(BeUniqueTaxNumber)
                 .When(x => !string.IsNullOrWhiteSpace(x.TaxNumber))
            .WithMessage(ValidationMessage.ShouldBeUnique);

        RuleFor(x => x.OrganizationType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.RegistrationNumber)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100")
            .MustAsync(BeUniqueRegistrationNumber)
                 .When(x => !string.IsNullOrWhiteSpace(x.RegistrationNumber))
            .WithMessage(ValidationMessage.ShouldBeUnique);

        RuleFor(x => x.RegistrationDate)
            .Must(BeValidDate).WithMessage(ValidationMessage.InvalidDate);

        RuleFor(x => x.Address)
            .NotNull().WithMessage(ValidationMessage.NotNull)
            .SetValidator(new UpsertAddressCommandValidator(_context, onlyArtsakhAllowed: true));

        RuleFor(x => x.OwnershipPercentage)
            .GreaterThan(0)
            .LessThanOrEqualTo(100)
            .WithMessage(ValidationMessage.OwnershipPercentageRange);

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
             .WithMessage(ValidationMessage.CoOwnersShouldBeEmptyIfFullOwnership)
             
             .MustAsync(NotContainMergedPersons)
             .WithMessage(ValidationMessage.MergedPersonNotAllowed);
    }

    private async Task<bool> NotContainMergedPersons(List<CoOwnerWithPercentage>? coOwners, CancellationToken cancellationToken)
    {
        if (coOwners == null || coOwners.Count == 0)
        {
            return true;
        }

        var coOwnerIds = coOwners.Select(c => c.CoOwnerId).ToList();

        return !await _context.People
            .AnyAsync(p => coOwnerIds.Contains(p.Id) && p.MergedToPersonId != null, cancellationToken);
    }

    private bool BeValidDate(string? date)
    {
        if (string.IsNullOrWhiteSpace(date))
            return true;

        if (DateTime.TryParse(date, out var parsedDate))
        {
            return parsedDate <= DateTime.UtcNow;
        }

        return false;
    }

    private async Task<bool> BeUniqueTaxNumber(string taxNumber, CancellationToken cancellationToken)
    {
        return !await _context.LegalPeople
            .AnyAsync(lp => lp.TaxNumber == taxNumber, cancellationToken);
    }

    private async Task<bool> BeUniqueRegistrationNumber(string registrationNumber, CancellationToken cancellationToken)
    {
        return !await _context.LegalPeople
            .AnyAsync(lp => lp.RegistrationNumber == registrationNumber, cancellationToken);
    }
}
