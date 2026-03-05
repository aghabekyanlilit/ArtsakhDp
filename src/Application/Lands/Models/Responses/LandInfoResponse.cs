using ArtsakhApp.Application.Lands.Models.Responses.Base;

namespace ArtsakhApp.Application.Lands.Models.Responses;
public class LandInfoResponse : LandBaseResponse
{
    public Guid? OwnerPersonId { get; set; }
    public string? OwnerFullName { get; set; }
    public string? FirstCoOwnerSocialCard { get; set; }
    public int AdditionalCoOwnerCount { get; set; }
}
