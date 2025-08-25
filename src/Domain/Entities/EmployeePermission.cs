namespace ArtsakhApp.Domain.Entities;
public class EmployeePermission : BaseAuditableEntity
{
    public Guid EmployeeProfileId { get; set; }
    public EmployeeProfile EmployeeProfile { get; set; }
    public InformationType InformationType { get; set; } 
    public ActionType ActionType { get; set; }
}
