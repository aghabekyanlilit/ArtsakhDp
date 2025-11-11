using ArtsakhApp.Application.LegalPeople.Models.Responses.Base;

namespace ArtsakhApp.Application.LegalPeople.Models.Responses;
public class LegalPersonInfoResponse : LegalPersonBaseResponse
{
    public string? OwnerFullName { get; set; }
    public string? FirstCoOwnerSocialCard { get; set; }
    public int AdditionalCoOwnerCount { get; set; }
}
