using ArtsakhApp.Application.Addresses.Models.Commands;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonAddressInfoValidator : AbstractValidator<PersonAddressInfo>
{
    public PersonAddressInfoValidator(IApplicationDbContext context)
    {
        When(x => x.AddressMatches, () =>
        {
            RuleFor(x => x.RegistrationAddress)
                .Must(addr =>
                    addr == null ||
                    (addr.RepublicId == null &&
                     addr.ProvinceId == null &&
                     addr.CommunityId == null &&
                     string.IsNullOrWhiteSpace(addr.StreetAndNumber)))
                .WithMessage("Registration address must be empty if AddressMatches is true.");
        });

        When(x => !x.AddressMatches, () =>
        {
            RuleFor(x => x.RegistrationAddress)
                .NotNull().WithMessage("Registration address is required when addresses do not match.");

            When(x => x.RegistrationAddress != null, () =>
            {
                RuleFor(x => x.RegistrationAddress!)
                    .SetValidator(new UpsertAddressCommandValidator(context));
            });
        });

        When(x => x.ResidentialAddress is not null, () =>
        {
            RuleFor(x => x.ResidentialAddress!)
                .SetValidator(new UpsertAddressCommandValidator(context, isResidential: true));
        });

        When(x => x.Birthplace is not null, () =>
        {
            RuleFor(x => x.Birthplace!)
                .SetValidator(new UpsertAddressCommandValidator(context));
        });
    }
}
