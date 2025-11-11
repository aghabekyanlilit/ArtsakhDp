using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Responses.Base;

namespace ArtsakhApp.Application.LegalPeople.Models.Responses;
public class UserLegalPersonResponse : LegalPersonBaseResponse
{
    public List<OwnerResponse> CoOwners { get; set; }
    public bool IsAttached { get; set; }
}
