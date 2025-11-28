using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
using ArtsakhApp.Application.LegalPeople.Models.Responses.Base;

namespace ArtsakhApp.Application.LegalPeople.Models.Responses;

public class LegalPersonDetailResponse : LegalPersonBaseResponse
{
    public OwnerResponse Owner { get; set; }
    public List<CoOwnerDetailResponse> CoOwners { get; set; }
}
