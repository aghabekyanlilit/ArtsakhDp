using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.WebIdentity.Identity.Users.Models;
using ArtsakhApp.WebIdentity.Identity.Users.Responses;

namespace ArtsakhApp.WebIdentity.Identity.Users;

public interface IUserService
{
    Task CompleteUserProfileAsync(PersonExtendedRequest request, List<CreateFileMetadataRequest> createFileRequests, CancellationToken cancellationToken);
    Task UpdateEmployeeAsync(UpdateEmployeeRequest dto, CancellationToken cancellationToken);
    Task<PaginatedList<UserResponse>> GetUsersByDisabledStatusAsync(GetUsersByDisabledStatusQuery query, CancellationToken cancellationToken);
    Task<List<EmployeePermissionResponse>> GetPermissionsByEmployeeIdAsync(string userId, CancellationToken cancellationToken);
    Task DisableUserAsync(string userId, CancellationToken cancellationToken);
    Task RestoreUserAsync(string userId, CancellationToken cancellationToken);
    Task<EmployeeResponse> GetEmployeeByIdAsync(string userId, CancellationToken cancellationToken);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
    Task ApproveUserAsync(string userId, CancellationToken cancellationToken);
    Task RejectUserAsync(string userId, CancellationToken cancellationToken);
    Task<PaginatedList<CustomerResponse>> GetUsersByRegistrationStatusAsync(GetUsersByRegistrationStatusQuery query, CancellationToken cancellationToken);
    Task ChangeRegistrationStatusAsync(ChangeRegistrationStatusRequest request, CancellationToken cancellationToken);
}
