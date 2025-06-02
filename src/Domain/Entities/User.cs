using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.Domain.Entities;

public class User : IdentityUser
{
    public Guid? PersonId { get; set; }
    public Person Person { get; set; }
    public RegistrationStatus RegistrationStatus { get; set; }
    public DateTime CreatedAt { set; get; } = DateTime.UtcNow;
    public DateTime? DisableDate { get; set; }
    public ICollection<EmployeePermission> Permissions { get; set; }
}
