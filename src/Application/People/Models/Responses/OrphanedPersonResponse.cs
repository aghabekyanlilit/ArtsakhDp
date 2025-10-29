using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class OrphanedPersonResponse
{
    public Guid PersonId { get; set; }
    public string FullName { get; set; }
    public string? SocialCard { get; set; }
    public DateTime? Birthdate { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
}
