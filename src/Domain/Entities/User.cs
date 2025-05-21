using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.Domain.Entities;

public class User : IdentityUser
{
    public Guid? PersonId { get; set; }
    public Person Person { get; set; }
}
