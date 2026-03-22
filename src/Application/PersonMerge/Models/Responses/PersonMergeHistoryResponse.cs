namespace ArtsakhApp.Application.PersonMerge.Models.Responses;
public class PersonMergeHistoryResponse
{
    public Guid Id { get; set; }

    public Guid MergedPersonId { get; set; }
    public string MergedPersonFullName { get; set; }
    public string? MergedPersonSocialCard { get; set; }
    public string? MergedPersonOldSocialCard { get; set; }

    public string RetainedPersonFullName { get; set; }
    public string? RetainedPersonSocialCard { get; set; }
    public string? RetainedPersonOldSocialCard { get; set; }

    public DateTimeOffset MergedAt { get; set; }

    public string MergedByUser { get; set; }
    public string MergedByUserEmail { get; set; }
}
