namespace ArtsakhApp.Domain.Entities;
public class EmployeePermission : BaseAuditableEntity
{
    public string UserId { get; set; }
    public User User { get; set; }
    public InformationType InformationType { get; set; } 
    public ActionType ActionType { get; set; }
}
