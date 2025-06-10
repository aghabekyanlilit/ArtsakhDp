namespace ArtsakhApp.Domain.Entities;
public class PersonTranslation
{
    public Guid Id { get; set; }
    public string Language { get; set; }
    public string Firstname { get; set; }
    public string Middlename { get; set; }
    public string Lastname { get; set; }
    public Guid PersonId { get; set; }
    public Person Person { get; set; }
}
