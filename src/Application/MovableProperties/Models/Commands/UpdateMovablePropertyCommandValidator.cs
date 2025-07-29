using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;

namespace ArtsakhApp.Application.MovableProperties.Models.Commands;
public class UpdateMovablePropertyCommandValidator : AbstractValidator<UpdateMovablePropertyCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateMovablePropertyCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.Type)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.Brand)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.BodyType)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(100).WithMessage($"{ValidationMessage.MaxLengthPrefix}100");

        RuleFor(x => x.ReleaseDate)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(BeValidDate).WithMessage(ValidationMessage.InvalidDate);

        RuleFor(x => x.VinCode)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(50).WithMessage($"{ValidationMessage.MaxLengthPrefix}50");
            //.MustAsync(BeUniqueVinCode).WithMessage(ValidationMessage.VinCodeUnique);

        RuleFor(x => x.RegistrationNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(20).WithMessage($"{ValidationMessage.MaxLengthPrefix}20");
            //.MustAsync(BeUniqueRegistrationNumber).WithMessage(ValidationMessage.RegistrationNumberUnique);

        RuleFor(x => x.CoOwnerIds)
            .NotNull().WithMessage(ValidationMessage.NotNull)
            .Must(ids => ids.Distinct().Count() == ids.Count)
                .WithMessage(ValidationMessage.ShouldBeUnique);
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

    private async Task<bool> BeUniqueVinCode(UpdateMovablePropertyCommand command, string vinCode, CancellationToken cancellationToken)
    {
        return !await _context.MovableProperties
            .AnyAsync(m => m.VinCode == vinCode && m.Id != command.Id, cancellationToken);
    }

    private async Task<bool> BeUniqueRegistrationNumber(UpdateMovablePropertyCommand command, string regNumber, CancellationToken cancellationToken)
    {
        return !await _context.MovableProperties
            .AnyAsync(m => m.RegistrationNumber == regNumber && m.Id != command.Id, cancellationToken);
    }
}
