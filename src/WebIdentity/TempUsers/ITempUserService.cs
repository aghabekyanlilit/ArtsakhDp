using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.TempUsers;
public interface ITempUserService
{
    Task<User> GetByIdAsync(string tempUserId, ContactType contactType, CancellationToken cancellationToken);
}
