using ArtsakhApp.Application.Identity.Registration.Models.Commands;

namespace ArtsakhApp.Application.Identity.Registration;

public interface IRegistrationService
{
    public Task<string> RegisterAsync(RegistrationCommand request, CancellationToken cancellationToken);
    Task<string> RegisterEmployeeAsync(RegisterEmployeeCommand request, CancellationToken cancellationToken);
}
