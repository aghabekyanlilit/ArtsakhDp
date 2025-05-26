namespace ArtsakhApp.Domain.Entities;
public class RepublicContent
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public Language Language { set; get; }
    public Guid RepublicId { get; set; }
    public Republic Republic { get; set; }
}
