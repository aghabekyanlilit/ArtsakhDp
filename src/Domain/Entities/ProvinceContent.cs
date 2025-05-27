namespace ArtsakhApp.Domain.Entities;
public class ProvinceContent
{
    public Guid Id { get; set; }
    public string Name { get; set; }
    public Language Language { set; get; }
    public Guid ProvinceId { get; set; }
    public Province Province { get; set; }
}
