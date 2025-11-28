namespace ArtsakhApp.Application.AssetCoOwnerships.Models.Responses;

public class CoOwnerDetailResponse : OwnerResponse
{
    public DateTime? Birthdate { get; set; }
    public bool IsRegistered { get; set; }
}
