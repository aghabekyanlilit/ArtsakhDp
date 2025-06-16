namespace ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
public class CoOwnerResponse
{
    public Guid AssetCoOwnershipId { get; set; }
    public Guid PersonId { get; set; }
    public string FullName { get; set; }
    public string SocialCard {  get; set; }
    public decimal? OwnershipPercentage { get; set; }
}
