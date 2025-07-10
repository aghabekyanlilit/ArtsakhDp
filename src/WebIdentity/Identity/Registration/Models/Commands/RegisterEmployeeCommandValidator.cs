using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

public class RegisterEmployeeCommandValidator : AbstractValidator<RegisterEmployeeCommand>
{
    private readonly IApplicationDbContext _context;
    public RegisterEmployeeCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x)
           .SetValidator(x => new PersonBasicCommandValidator(_context));

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MinimumLength(6).WithMessage(ValidationMessage.PasswordTooShort);

        RuleFor(x => x.CountryCode)
          .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Email)
            .MustAsync(BeUniqueEmail).WithMessage(ValidationMessage.EmailAlreadyExists);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MustAsync(BeUniquePhone).WithMessage(ValidationMessage.PhoneAlreadyExists);

        When(x => x.IsLocalCitizen, () =>
        {
            RuleFor(x => x.SocialCard)
                .NotEmpty()
                .WithMessage(ValidationMessage.SocialCardRequiredForLocal)
                .Matches(ValidationPattern.SocialCard)
                .WithMessage(ValidationMessage.InvalidSocialCard)   
                .MustAsync(BeUniqueSocialCard).WithMessage(ValidationMessage.SocialCardExists);
        });

        When(x => !x.IsLocalCitizen, () =>
        {
            RuleFor(x => x.SocialCard)
                .Empty()
                .WithMessage(ValidationMessage.SocialCardMustBeEmptyForNonLocal);
        });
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

    private async Task<bool> BeUniqueSocialCard(string socialCard, CancellationToken cancellationToken)
    {
        return !await _context.People
            .AsNoTracking()
            .AnyAsync(p =>
                p.SocialCard == socialCard,
                cancellationToken);
    }
}

