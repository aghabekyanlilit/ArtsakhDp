namespace ArtsakhApp.Application.PersonMerge.Models.Responses;
public class PersonMergeHistoryResponse
{
    public Guid Id { get; set; }

    public string MergedPersonFullName { get; set; }
    public string MergedPersonSocialCard { get; set; }

    public string RetainedPersonFullName { get; set; }
    public string RetainedPersonSocialCard { get; set; }

    public DateTime MergedAt { get; set; }

    public string MergedByUserName { get; set; }
    public string MergedByUserEmail { get; set; }
}
