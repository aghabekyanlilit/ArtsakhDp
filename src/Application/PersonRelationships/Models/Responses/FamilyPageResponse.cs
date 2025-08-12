using ArtsakhApp.Application.PersonRelationships.Models.Responses.Base;

namespace ArtsakhApp.Application.PersonRelationships.Models.Responses;
public class FamilyPageResponse
{
    public FamilyMemberBaseResponse Head { get; set; }
    public List<FamilyMemberResponse> Members { get; set; }
}
