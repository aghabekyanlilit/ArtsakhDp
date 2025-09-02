using ArtsakhApp.Application.Buildings.Models.Responses.Base;

namespace ArtsakhApp.Application.Buildings.Models.Responses;
public class BuildingInfoResponse : BuildingBaseResponse
{
    public string Code { get; set; }
    public string? FirstCoOwnerSocialCard { get; set; }
    public int AdditionalCoOwnerCount { get; set; }
}
