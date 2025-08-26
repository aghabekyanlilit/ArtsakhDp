namespace ArtsakhApp.Domain.Entities;
public class EmployeeProfile
{
    public Guid Id { get; set; }

    public string FirstName { get; set; }
    public string MiddleName { get; set; }
    public string LastName { get; set; }

    public string UserId { get; set; }
    public User User { get; set; }
    public ICollection<EmployeePermission> Permissions { get; set; }
}
