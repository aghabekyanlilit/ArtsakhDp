//using ArtsakhApp.Application._Common.Constants;
//using ArtsakhApp.Application.Common.Interfaces;
//using ArtsakhApp.Application.DbContexts;
//using ArtsakhApp.Application.People.Models.Commands.Shared.Validators;

//namespace ArtsakhApp.Application.PersonRelationships.Models.Commands;
//public class AddFamilyMemberCommandValidator : AbstractValidator<AddFamilyMemberCommand>
//{
//    public AddFamilyMemberCommandValidator(
//        IApplicationDbContext context,
//        ICurrentUserService currentUserService)
//    {
//        RuleFor(x => x.Person)
//            .NotNull().WithMessage(ValidationMessage.NotEmpty)
//            .SetValidator(new PersonDetailsCommandValidator(context, currentUserService, isCreateMode: false));

//        RuleFor(x => x.RelationshipType)
//            .IsInEnum().WithMessage(ValidationMessage.InvalidRelationshipType);
//    }
//}
