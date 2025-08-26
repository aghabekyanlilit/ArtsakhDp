using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain.Constants;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

public class RegisterEmployeeCommandValidator : AbstractValidator<RegisterEmployeeCommand>
{
    private readonly IApplicationDbContext _context;
    private const int MaxLengthValue = 50;
    private static readonly string[] AllowedRoles =
    {
        Roles.Admin,
        Roles.Coordinator,
        Roles.Operator,
        Roles.Secretary
    };

    public RegisterEmployeeCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x.PreferredLanguage)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.MiddleName)
           .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
           .MaximumLength(MaxLengthValue).WithMessage($"{ValidationMessage.MaxLengthPrefix}{MaxLengthValue}");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MinimumLength(6).WithMessage(ValidationMessage.PasswordTooShort);

        RuleFor(x => x.CountryCode)
          .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Must(role => AllowedRoles.Contains(role))
            .WithMessage(ValidationMessage.InvalidRole);

        RuleFor(x => x.Email)
            .MustAsync(BeUniqueEmail).WithMessage(ValidationMessage.EmailAlreadyExists);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MustAsync(BeUniquePhone).WithMessage(ValidationMessage.PhoneAlreadyExists);
    }
    private async Task<bool> BeUniqueEmail(string email, CancellationToken cancellationToken)
    {
        return !await _context.Users.AnyAsync(u => u.Email == email, cancellationToken);
    }

    private async Task<bool> BeUniquePhone(RegisterEmployeeCommand command, string phone, CancellationToken cancellationToken)
    {
        return !await _context.Users.AnyAsync(
            u => u.PhoneNumber == phone && u.CountryCode == command.CountryCode,
            cancellationToken);
    }
}

