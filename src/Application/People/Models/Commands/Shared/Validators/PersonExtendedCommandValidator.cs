using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Update;

namespace ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
public class PersonExtendedCommandValidator : AbstractValidator<PersonExtendedCommand>
{
    private readonly IApplicationDbContext _context;
    public PersonExtendedCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.Identity)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new PersonIdentityInfoValidator());

        RuleFor(x => x.Address)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new PersonAddressInfoValidator(_context));

        RuleFor(x => x.Common)
            .SetValidator(new CommonExtraInfoValidator())
            .When(x => x.Common != null);

        RuleFor(x => x.Specific)
            .SetValidator(new PersonSpecificExtraInfoValidator())
            .When(x => x.Specific != null);
    }
}
