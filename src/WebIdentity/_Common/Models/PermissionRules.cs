using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.WebIdentity._Common.Models;

public static class PermissionRules
{
    public static readonly Dictionary<InformationType, HashSet<ActionType>> AllowedPermissions =
        new()
        {
            { InformationType.Person, new HashSet<ActionType> { ActionType.Edit, ActionType.Process, ActionType.Review, ActionType.Approve, ActionType.Reject } },
            { InformationType.FamilyMember, new HashSet<ActionType> { ActionType.Edit, ActionType.Process, ActionType.Review, ActionType.Approve, ActionType.Reject } },
            { InformationType.Building, new HashSet<ActionType> { ActionType.Edit, ActionType.Process, ActionType.Review, ActionType.Approve, ActionType.Reject } },
            { InformationType.Land, new HashSet<ActionType> { ActionType.Edit, ActionType.Process, ActionType.Review, ActionType.Approve, ActionType.Reject } },
            { InformationType.MovableProperty, new HashSet<ActionType> { ActionType.Edit, ActionType.Process, ActionType.Review, ActionType.Approve, ActionType.Reject } },
            { InformationType.LegalPerson, new HashSet<ActionType> { ActionType.Edit, ActionType.Process, ActionType.Review, ActionType.Approve, ActionType.Reject } },
        };
}
