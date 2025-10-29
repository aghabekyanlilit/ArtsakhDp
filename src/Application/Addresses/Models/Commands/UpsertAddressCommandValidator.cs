using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Addresses.Models.Commands;
public class UpsertAddressCommandValidator : AbstractValidator<UpsertAddressCommand>
{
    private readonly IApplicationDbContext _context;
    private readonly bool _isResidential;
    private readonly bool _onlyArtsakhAllowed;
    public UpsertAddressCommandValidator(IApplicationDbContext context, bool isResidential = false, bool onlyArtsakhAllowed = false)
    {
        _context = context;
        _isResidential = isResidential;
        _onlyArtsakhAllowed = onlyArtsakhAllowed;

        RuleFor(x => x.RepublicId)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .MustAsync(BeActiveRepublic).WithMessage(ValidationMessage.RepublicDeactivated);

        RuleFor(x => x.StreetAndNumber)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        When(_ => _isResidential, () =>
        {
            RuleFor(x => x.RepublicId)
                .MustAsync(NotBeArtsakhRepublic)
                .WithMessage("Artsakh cannot be selected as a residential address.");
        });

        When(_ => _onlyArtsakhAllowed, () =>
        {
            RuleFor(x => x.RepublicId)
                .MustAsync(IsArtsakhRepublic)
                .WithMessage("Only the Artsakh Republic can be selected for this type of address.");
        });

        WhenAsync(IsHomelandRepublic, () =>
        {
            RuleFor(x => x.ProvinceId)
                .NotNull().WithMessage(ValidationMessage.NotEmpty)
                .MustAsync(BeActiveProvince).WithMessage(ValidationMessage.ProvinceDeactivated);

            RuleFor(x => x.CommunityId)
                .NotNull().WithMessage(ValidationMessage.NotEmpty)
                .MustAsync(BeActiveCommunity).WithMessage(ValidationMessage.CommunityDeactivated);

            RuleFor(x => x)
                .MustAsync(ProvinceBelongsToRepublic)
                .WithMessage(ValidationMessage.ProvinceMustBelongToRepublic);

            RuleFor(x => x)
                .MustAsync(CommunityBelongsToProvince)
                .WithMessage(ValidationMessage.CommunityMustBelongToProvince);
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

    private async Task<bool> BeActiveRepublic(Guid? republicId, CancellationToken ct)
    {
        if (republicId == null)
            return true;

        var disableTime = await _context.Republics
            .Where(r => r.Id == republicId)
            .Select(r => r.DisableTime)
            .FirstOrDefaultAsync(ct);

        return disableTime == null;
    }

    private async Task<bool> BeActiveProvince(Guid? provinceId, CancellationToken ct)
    {
        if (provinceId == null)
            return true;

        var disableTime = await _context.Provinces
            .Where(p => p.Id == provinceId)
            .Select(p => p.DisableTime)
            .FirstOrDefaultAsync(ct);

        return disableTime == null;
    }

    private async Task<bool> BeActiveCommunity(Guid? communityId, CancellationToken ct)
    {
        if (communityId == null)
            return true;

        var disableTime = await _context.Communities
            .Where(c => c.Id == communityId)
            .Select(c => c.DisableTime)
            .FirstOrDefaultAsync(ct);

        return disableTime == null;
    }

    private async Task<bool> ProvinceBelongsToRepublic(UpsertAddressCommand command, CancellationToken ct)
    {
        if (command.ProvinceId == null || command.RepublicId == null)
            return true;

        var provinceRepublicId = await _context.Provinces
            .Where(p => p.Id == command.ProvinceId)
            .Select(p => p.RepublicId)
            .FirstOrDefaultAsync(ct);

        return provinceRepublicId == command.RepublicId;
    }

    private async Task<bool> CommunityBelongsToProvince(UpsertAddressCommand command, CancellationToken ct)
    {
        if (command.CommunityId == null || command.ProvinceId == null)
            return true;

        var communityProvinceId = await _context.Communities
            .Where(c => c.Id == command.CommunityId)
            .Select(c => c.ProvinceId)
            .FirstOrDefaultAsync(ct);

        return communityProvinceId == command.ProvinceId;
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

    private async Task<bool> IsArtsakhRepublic(Guid? republicId, CancellationToken ct)
    {
        if (republicId == null) return false;

        var republicType = await _context.Republics
            .Where(r => r.Id == republicId)
            .Select(r => r.RepublicType)
            .FirstOrDefaultAsync(ct);

        return republicType == RepublicType.Artsakh;
    }
}
