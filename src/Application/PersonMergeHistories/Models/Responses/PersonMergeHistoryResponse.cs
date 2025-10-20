namespace ArtsakhApp.Application.PersonMergeHistories.Models.Responses;
public class PersonMergeHistoryResponse
{
    public Guid Id { get; set; }

    public Guid MergedPersonId { get; set; }
    public string MergedPersonFullName { get; set; }

    public Guid RetainedPersonId { get; set; }
    public string RetainedPersonFullName { get; set; }

    public DateTime MergedAt { get; set; }

    public string MergedByUserId { get; set; }
    public string MergedByUserName { get; set; }
}
