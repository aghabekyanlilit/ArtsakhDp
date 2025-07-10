using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.WebIdentity.Employees.Models.Commands;

public class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    private readonly IApplicationDbContext _context;

    public UpdateEmployeeCommandValidator(IApplicationDbContext context)
    {
        _context = context;

        RuleFor(x => x)
           .SetValidator(x => new PersonBasicCommandValidator(_context));

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .EmailAddress().WithMessage(ValidationMessage.InvalidEmailFormat)
            .MustAsync(BeUniqueEmail).WithMessage(ValidationMessage.EmailAlreadyExists);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MustAsync(BeUniquePhone).WithMessage(ValidationMessage.PhoneAlreadyExists);

        RuleFor(x => x.CountryCode)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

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
                .MustAsync(BeEmptyOrSameSocialCard)
                .WithMessage(ValidationMessage.SocialCardMustBeUnchangedOrEmptyForNonLocal);
        });
    }

    private async Task<bool> BeUniqueEmail(UpdateEmployeeCommand command, string email, CancellationToken cancellationToken)
    {
        return !await _context.Users
            .AnyAsync(u => u.Email == email && u.Id != command.UserId, cancellationToken);
    }

    private async Task<bool> BeUniquePhone(UpdateEmployeeCommand command, string phone, CancellationToken cancellationToken)
    {
        return !await _context.Users
            .AnyAsync(u =>
                u.PhoneNumber == phone &&
                u.CountryCode == command.CountryCode &&
                u.Id != command.UserId,
                cancellationToken);
    }

    private async Task<bool> BeUniqueSocialCard(UpdateEmployeeCommand command, string socialCard, CancellationToken cancellationToken)
    {
        var personId = await _context.Users
            .AsNoTracking()
            .Where(x => x.Id == command.UserId)
            .Select(x => x.PersonId)
            .FirstOrDefaultAsync(cancellationToken);

        return !await _context.People
            .AsNoTracking()
            .AnyAsync(p =>
                p.SocialCard == socialCard &&
                p.Id != personId,
                cancellationToken);
    }

    private async Task<bool> BeEmptyOrSameSocialCard(UpdateEmployeeCommand command, string socialCard, CancellationToken cancellationToken)
    {
        var personId = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == command.UserId)
            .Select(u => u.PersonId)
            .FirstOrDefaultAsync(cancellationToken);

        var existingSocialCard = await _context.People
            .AsNoTracking()
            .Where(p => p.Id == personId)
            .Select(p => p.SocialCard)
            .FirstOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(socialCard))
            return true;

        if (socialCard == existingSocialCard)
            return true;

        return false;
    }
}
