using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.Lands.Models.Commands;
public class UpdateLandCommandValidator : AbstractValidator<UpdateLandCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateLandCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.LandType)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.Area)
            .GreaterThan(0).WithMessage(ValidationMessage.GreaterThanZero);

        RuleFor(x => x.CertificateNumber)
          .Cascade(CascadeMode.Stop)
          .MaximumLength(50).WithMessage($"{ValidationMessage.MaxLengthPrefix}50")
          .MustAsync(BeUniqueCertificateNumber)
              .When(x => !string.IsNullOrWhiteSpace(x.CertificateNumber))
          .WithMessage(ValidationMessage.ShouldBeUnique);

        RuleFor(x => x.Address)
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

    private async Task<bool> BeUniqueCertificateNumber(UpdateLandCommand command, string certificateNumber, CancellationToken cancellationToken)
    {
        return !await _context.Lands
            .AnyAsync(l => l.CertificateNumber == certificateNumber && l.Id != command.Id, cancellationToken);
    }
}
