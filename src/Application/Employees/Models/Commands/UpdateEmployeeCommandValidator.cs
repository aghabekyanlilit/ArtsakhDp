using ArtsakhApp.Application._Common.Constants;
using ArtsakhApp.Application._Common.Helpers;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;
using ArtsakhApp.Domain.Constants;
using ArtsakhApp.Application.Identity.Registration.Models.Commands;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Application.Employees.Models.Commands;

public class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    private readonly IApplicationDbContext _context;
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

        RuleFor(x => x.Name)
            .NotNull().WithMessage(ValidationMessage.NotEmpty)
            .SetValidator(new PersonNameInfoValidator());

        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty);

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .MaximumLength(254).WithMessage(ValidationMessage.EmailInvalidLength)
            .Matches(ValidationPattern.Email)
            .WithMessage(ValidationMessage.InvalidEmailFormat)
            .MustAsync(BeUniqueEmail).WithMessage(ValidationMessage.EmailAlreadyExists);

        RuleFor(x => x.CountryCode)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Matches(ValidationPattern.CountryCode).WithMessage(ValidationMessage.InvalidCountryCode);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
            .Matches(ValidationPattern.PhoneNumber).WithMessage(ValidationMessage.InvalidPhoneFormat)
            .Must((model, phone) => PhoneValidationHelper.BeValidPhone(model.CountryCode, phone))
            .WithMessage(ValidationMessage.PhoneDoesNotMatchCountryCode)
            .MustAsync(BeUniquePhone).WithMessage(ValidationMessage.PhoneAlreadyExists);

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
                .IsInEnum().WithMessage(ValidationMessage.InvalidEnum);

            permission.RuleFor(p => p.ActionTypes)
                .NotNull().WithMessage(ValidationMessage.NotNull)
                .NotEmpty().WithMessage(ValidationMessage.NotEmpty)
                .Must(actionTypes => actionTypes.All(Enum.IsDefined))
                .WithMessage(ValidationMessage.InvalidEnum);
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
