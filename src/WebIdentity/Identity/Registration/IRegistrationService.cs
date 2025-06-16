using ArtsakhApp.WebIdentity.Identity.Registration.Models.Commands;

namespace ArtsakhApp.WebIdentity.Identity.Registration;

public interface IRegistrationService
{
    public Task<string> RegisterAsync(RegistrationCommand request, CancellationToken cancellationToken);
    Task<string> RegisterEmployeeAsync(RegisterEmployeeCommand request, CancellationToken cancellationToken);
}
