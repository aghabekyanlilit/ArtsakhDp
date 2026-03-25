namespace ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;
public class CoOwnerResponse
{
    public Guid Id { get; set; }
    public string FullName { get; set; }
    public string? SocialCard {  get; set; }
    public decimal? OwnershipPercentage { get; set; }
    public DateTime Birthdate { get; set; }
}
