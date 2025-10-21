namespace ArtsakhApp.Application.CurrentUsers;

public interface ICurrentUserService
{
    string? Id { get; }
    Guid? PersonId { get; }
    bool IsInRole(string role);
    IEnumerable<string> GetUserRoles();
    bool IsEmployee();
    bool IsCustomer();
}
