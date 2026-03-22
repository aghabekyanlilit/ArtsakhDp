namespace ArtsakhApp.Domain.Entities;
public class PersonMergeHistory
{
    public Guid Id { get; set; }
    public Guid MergedPersonId { get; set; }      // the one being merged away
    public Person MergedPerson { get; set; }
    public string? MergedPersonOldSocialCard { get; set; }

    public Guid RetainedPersonId { get; set; }    // the one that stays
    public Person RetainedPerson { get; set; }
    public string? RetainedPersonOldSocialCard { get; set; }

    public DateTimeOffset MergedAt { get; set; }
    public string MergedByUserId { get; set; }
    public User MergedByUser { get; set; }
}
