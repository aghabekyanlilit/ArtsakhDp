using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Addresses.Models.Commands;
public class UpsertAddressCommandValidator : AbstractValidator<UpsertAddressCommand>
{
    private readonly IApplicationDbContext _context;
    private readonly bool _isResidential;
    public UpsertAddressCommandValidator(IApplicationDbContext context, bool isResidential = false)
    {
        _context = context;
        _isResidential = isResidential;

        RuleFor(x => x.RepublicId)
            .NotNull().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.StreetAndNumber)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        When(_ => _isResidential, () =>
        {
            RuleFor(x => x.RepublicId)
                .MustAsync(NotBeArtsakhRepublic)
                .WithMessage("Artsakh cannot be selected as a residential address.");
        });

        WhenAsync(IsHomelandRepublic, () =>
        {
            RuleFor(x => x.ProvinceId)
                .NotNull().WithMessage(ValidationMessage.NotEmpty);

            RuleFor(x => x.CommunityId)
                .NotNull().WithMessage(ValidationMessage.NotEmpty);
        });

        WhenAsync(IsNotHomelandRepublic, () =>
        {
            RuleFor(x => x.ProvinceId)
                .Must(x => x == null)
                .WithMessage("ProvinceId must be empty for non-Homeland republics.");

            RuleFor(x => x.CommunityId)
                .Must(x => x == null)
                .WithMessage("CommunityId must be empty for non-Homeland republics.");
        });
        _isResidential = isResidential;
    }

    private async Task<bool> IsHomelandRepublic(UpsertAddressCommand command, CancellationToken ct)
    {
        if (command.RepublicId == null)
            return false;

        var republicType = await _context.Republics
            .Where(r => r.Id == command.RepublicId)
            .Select(r => r.RepublicType)
            .FirstOrDefaultAsync(ct);

        return republicType == RepublicType.Artsakh
                || republicType == RepublicType.Armenia;
    }

    private async Task<bool> IsNotHomelandRepublic(UpsertAddressCommand command, CancellationToken ct)
    {
        if (command.RepublicId == null)
            return true;

        var republicType = await _context.Republics
            .Where(r => r.Id == command.RepublicId)
            .Select(r => r.RepublicType)
            .FirstOrDefaultAsync(ct);

        return republicType != RepublicType.Artsakh
            && republicType != RepublicType.Armenia;
    }

    private async Task<bool> NotBeArtsakhRepublic(Guid? republicId, CancellationToken ct)
    {
        if (republicId == null)
            return true;

        var republicType = await _context.Republics
            .Where(r => r.Id == republicId)
            .Select(r => r.RepublicType)
            .FirstOrDefaultAsync(ct);

        return republicType != RepublicType.Artsakh;
    }
}
