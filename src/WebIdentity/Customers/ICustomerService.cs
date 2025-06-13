using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.WebIdentity.Users.Models;
using ArtsakhApp.WebIdentity.Users.Responses;

namespace ArtsakhApp.WebIdentity.Customers;

public interface ICustomerService
{
    Task<PaginatedList<CustomerResponse>> GetUsersByRegistrationStatusAsync(GetUsersByRegistrationStatusQuery query, CancellationToken cancellationToken);
    Task ChangeRegistrationStatusAsync(ChangeRegistrationStatusRequest request, CancellationToken cancellationToken);
}
