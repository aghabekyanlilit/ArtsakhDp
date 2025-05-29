using ArtsakhApp.Application.Identity.Registration.Models;
using ArtsakhApp.WebIdentity.Identity.Registration.Models;

namespace ArtsakhApp.WebIdentity.Identity.Registration;

public interface IRegistrationService
{
    public Task<string> RegisterAsync(RegistrationRequest request, CancellationToken cancellationToken);
    Task<string> RegisterEmployeeAsync(RegisterEmployeeRequest request, CancellationToken cancellationToken);
}
