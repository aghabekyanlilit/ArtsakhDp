using ArtsakhApp.Application.PersonRelationships;
using ArtsakhApp.Application.PersonRelationships.Models;

namespace ArtsakhApp.Web.Endpoints.PersonRelationships;

public static class AddFamilyMemberEndpoint
{
    public static async Task<IResult> ExecuteAsync(
       AddFamilyMembersRequest request,
       IPersonRelationshipService service,
       CancellationToken cancellationToken)
    {
        await service.AddFamilyMembersAsync(request, cancellationToken);
        return Results.Ok(new
        {
            Message = "Family members added successfully."
        });
    }
}
