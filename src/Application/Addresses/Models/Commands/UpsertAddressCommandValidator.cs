using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Addresses.Models.Commands;
public class UpsertAddressCommandValidator : AbstractValidator<UpsertAddressCommand>
{
    private readonly IApplicationDbContext _context;

    public UpsertAddressCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.RepublicId)
            .NotNull().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.StreetAndNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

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
    }

    private async Task<bool> IsHomelandRepublic(UpsertAddressCommand command, CancellationToken ct)
    {
        if (command.RepublicId == null)
            return false;

        var republic = await _context.Republics
            .Where(r => r.Id == command.RepublicId)
            .Select(r => r.RepublicType)
            .FirstOrDefaultAsync(ct);

        return republic == RepublicType.Homeland;
    }

    private async Task<bool> IsNotHomelandRepublic(UpsertAddressCommand command, CancellationToken ct)
    {
        if (command.RepublicId == null)
            return true;

        var republic = await _context.Republics
            .Where(r => r.Id == command.RepublicId)
            .Select(r => r.RepublicType)
            .FirstOrDefaultAsync(ct);

        return republic != RepublicType.Homeland;
    }
}
