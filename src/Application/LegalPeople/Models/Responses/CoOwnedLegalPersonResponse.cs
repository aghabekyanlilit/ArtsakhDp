using ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;

namespace ArtsakhApp.Application.LegalPeople.Models.Responses;
public class CoOwnedLegalPersonResponse : LegalPersonResponse
{
    public OwnerResponse Owner { get; set; }
}
