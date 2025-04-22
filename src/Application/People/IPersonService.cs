using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People;
public interface IPersonService
{
    Task<Guid> StartPersonProfileAsync(PersonBasicDto dto, CancellationToken cancellationToken); // phase 1
    Task CompletePersonProfileAsync(Guid personId, PersonExtendedDto dto, CancellationToken cancellationToken); // phase 2
    Task<Guid> CreatePersonAsync(FullPersonDto dto, CancellationToken cancellationToken); // full family member creation
    Task<PersonResponse?> GetBySocialCardAsync(string socialCard, CancellationToken cancellationToken);
    Task<PersonResponse?> GetByIdentifierNumberAsync(string identifierNumber, CancellationToken cancellationToken);
    Task EnsureLanguageFieldsExistAsync(Guid personId, Language language, PersonBasicDto dto, CancellationToken cancellationToken);
}
