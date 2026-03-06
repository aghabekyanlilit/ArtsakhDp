using ArtsakhApp.Application.MovableProperties.Models.Responses.Base;

namespace ArtsakhApp.Application.MovableProperties.Models.Responses;
public class MovablePropertyInfoResponse : MovablePropertyBaseResponse
{
    public Guid? OwnerPersonId { get; set; }
    public string? OwnerFullName { get; set; }
    public string? FirstCoOwnerSocialCard { get; set; }
    public int AdditionalCoOwnerCount { get; set; }
}
