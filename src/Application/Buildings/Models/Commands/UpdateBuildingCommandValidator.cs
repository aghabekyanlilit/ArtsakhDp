using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.Buildings.Models.Commands;
public class UpdateBuildingCommandValidator : AbstractValidator<UpdateBuildingCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateBuildingCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.BuildingType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.Area)
            .GreaterThan(0).WithMessage(ValidationMessage.GreaterThanZero);

        RuleFor(x => x.CertificateNumber)
            .Cascade(CascadeMode.Stop)
            .MaximumLength(50).WithMessage($"{ValidationMessage.MaxLengthPrefix}50")
            .MustAsync(BeUniqueCertificateNumber)
                .When(x => !string.IsNullOrWhiteSpace(x.CertificateNumber))
            .WithMessage(ValidationMessage.ShouldBeUnique);

        RuleFor(x => x.RegistrationAddress)
            .NotNull().WithMessage(ValidationMessage.NotNull)
            .SetValidator(new UpsertAddressCommandValidator(_context, onlyArtsakhAllowed: true));

        RuleFor(x => x.CoOwnerIds)
            .Must(ids => ids == null || ids.Count == 0 || ids.Distinct().Count() == ids.Count)
            .WithMessage(ValidationMessage.ShouldBeUnique)
            .MustAsync(NotContainMergedPersons)
            .WithMessage(ValidationMessage.MergedPersonNotAllowed);
    }

    private async Task<bool> NotContainMergedPersons(List<Guid>? coOwnerIds, CancellationToken cancellationToken)
    {
        if (coOwnerIds == null || coOwnerIds.Count == 0)
        {
            return true;
        }

        return !await _context.People
            .AnyAsync(p => coOwnerIds.Contains(p.Id) && p.MergedToPersonId != null, cancellationToken);
    }

    private async Task<bool> BeUniqueCertificateNumber(UpdateBuildingCommand command, string certificateNumber, CancellationToken cancellationToken)
    {
        return !await _context.Buildings
            .AnyAsync(b => b.CertificateNumber == certificateNumber && b.Id != command.Id, cancellationToken);
    }
}
