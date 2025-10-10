namespace ArtsakhApp.Application.CurrentUsers;

public interface ICurrentUserService
{
    string? Id { get; }
    Guid? PersonId { get; }
    bool IsInRole(string role);
    bool IsEmployee();
    bool IsCustomer();
}
