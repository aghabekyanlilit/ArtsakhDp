namespace ArtsakhApp.Domain.Entities;
public class CommunityContent
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public Language Language { set; get; }
    public Guid CommunityId { get; set; }
    public Community Community { get; set; }
}
