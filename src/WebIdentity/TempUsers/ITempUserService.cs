using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;
using ArtsakhApp.WebIdentity.TempUsers.Models.Responses;

namespace ArtsakhApp.Application.TempUsers;
public interface ITempUserService
{
    Task<User> GetByIdAsync(string tempUserId, ContactType contactType, CancellationToken cancellationToken);
    Task<TempUserResponse> GetTempUserDataAsync(string tempUserId, CancellationToken cancellationToken);
}
