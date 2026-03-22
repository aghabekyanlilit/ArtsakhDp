using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Commands.Shared;
public class PersonIdentityInfo
{
    public bool IsLocalCitizen { get; set; }
    public string SocialCard { get; set; }
    public IdentityDocumentType IdentityDocumentType { get; set; }
    public string IdentityDocumentNumber { get; set; }
    public string DocumentIssueDate { get; set; }
    public string DocumentExpiryDate { get; set; }
    public string DocumentIssuer { get; set; }
    public Gender Gender { get; set; }
}
