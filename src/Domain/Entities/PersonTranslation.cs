namespace ArtsakhApp.Domain.Entities;
public class PersonTranslation : BaseAuditableEntity
{
    public string Language { get; set; }
    public string FirstName { get; set; }
    public string MiddleName { get; set; }
    public string LastName { get; set; }
    public Guid PersonId { get; set; }
    public Person Person { get; set; }
}
