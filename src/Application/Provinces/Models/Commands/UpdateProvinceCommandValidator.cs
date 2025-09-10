using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.Provinces.Models.Commands;
public class UpdateProvinceCommandValidator : AbstractValidator<UpdateProvinceCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateProvinceCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.RepublicId)
            .NotEmpty()
            .WithMessage(ValidationMessage.NotEmpty)
            .NotNull()
            .WithMessage(ValidationMessage.NotNull);

        RuleFor(x => x.ProvinceContents)
            .NotEmpty()
            .WithMessage(ValidationMessage.Required)
            .NotNull()
            .WithMessage(ValidationMessage.Required)
            .Must(rc => rc.All(c => !string.IsNullOrWhiteSpace(c.Name)))
            .WithMessage(ValidationMessage.CannotBeWhitespace);
    }
}

