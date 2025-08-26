using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.WebIdentity.Employees.Models.Commands;

public class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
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

    public UpdateEmployeeCommandValidator(IApplicationDbContext context)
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
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
             .Must(role => AllowedRoles.Contains(role))
            .WithMessage(ValidationMessage.InvalidRole);

        RuleFor(x => x.Permissions)
            .Must((command, permissions) => ValidatePermissionsByRole(command, permissions))
            .WithMessage(command =>
                command.Role == Roles.Secretary
                ? ValidationMessage.SecretaryCannotHavePermissions
                : ValidationMessage.RoleMustHavePermissions
           );

        RuleForEach(x => x.Permissions).ChildRules(permission =>
        {
            permission.RuleFor(p => p.InformationType)
                .IsInEnum().WithMessage("Invalid InformationType");

            permission.RuleFor(p => p.ActionTypes)
                .Must(actionTypes => actionTypes != null && actionTypes.All(Enum.IsDefined))
                .WithMessage("ActionTypes cannot be empty and must contain valid values");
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

    private static bool ValidatePermissionsByRole(UpdateEmployeeCommand command, List<InformationActionPermissionDto> permissions)
    {
        if (command.Role == Roles.Secretary)
        {
            return permissions == null || permissions.Count == 0;
        }
        else
        {
            return permissions != null && permissions.Count > 0;
        }
    }
}
