namespace ArtsakhApp.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string? Id { get; }
    Guid? PersonId { get; }
}
