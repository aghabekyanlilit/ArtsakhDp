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
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(50).WithMessage($"{ValidationMessage.MaxLengthPrefix}50")
            .MustAsync(BeUniqueCertificateNumber)
            .WithMessage(ValidationMessage.ShouldBeUnique);

        RuleFor(x => x.Address)
            .NotNull().WithMessage(ValidationMessage.NotNull)
            .SetValidator(new UpsertAddressCommandValidator(_context));

        RuleFor(x => x.CoOwnerIds)
            .NotNull().WithMessage(ValidationMessage.NotNull)
            .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage(ValidationMessage.ShouldBeUnique);
    }

    private async Task<bool> BeUniqueCertificateNumber(UpdateLandCommand command, string certificateNumber, CancellationToken cancellationToken)
    {
        return !await _context.Lands
            .AnyAsync(l => l.CertificateNumber == certificateNumber && l.Id != command.Id, cancellationToken);
    }
}
