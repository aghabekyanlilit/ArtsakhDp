using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.WebIdentity.Customers.Models.Queries;
using ArtsakhApp.WebIdentity.Customers.Models.Responses;

namespace ArtsakhApp.WebIdentity.Customers;

public interface ICustomerService
{
    Task<PaginatedList<CustomerResponse>> GetUsersByProgressStatusAsync(GetUsersByProgressStatusQuery query, CancellationToken cancellationToken);
}
