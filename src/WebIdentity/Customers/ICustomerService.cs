using ArtsakhApp.Application.Common.Models;
using ArtsakhApp.WebIdentity.Customers.Models.Commands;
using ArtsakhApp.WebIdentity.Customers.Models.Queries;
using ArtsakhApp.WebIdentity.Customers.Models.Responses;

namespace ArtsakhApp.WebIdentity.Customers;

public interface ICustomerService
{
    Task<PaginatedList<CustomerResponse>> GetUsersByRegistrationStatusAsync(GetUsersByRegistrationStatusQuery query, CancellationToken cancellationToken);
    Task ChangeRegistrationStatusAsync(ChangeRegistrationStatusCommand request, CancellationToken cancellationToken);
}
