using ArtsakhApp.Application.FileMetadataEntries.Models;
using ArtsakhApp.Application.People.Models;
using ArtsakhApp.Application.People.Responses;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.People;
public interface IPersonService
{
    Task<Guid> StartPersonProfileAsync(PersonBasicRequest request, CancellationToken cancellationToken); // phase 1
    Task CompletePersonProfileAsync(PersonExtendedRequest request, List<CreateFileMetadataRequest> createFileMetadataRequests, CancellationToken cancellationToken); // phase 2
    Task<Guid> CreatePersonAsync(CreatePersonRequest request, List<CreateFileMetadataRequest> createFileMetadataRequests, CancellationToken cancellationToken); // full family member creation
    Task UpdateBasicInfoAsync(Guid? personId, Person? person, PersonBasicRequest request, CancellationToken cancellationToken);
    Task UpdatePersonAsync(UpdatePersonRequest request, CancellationToken cancellationToken);
    Task<PersonDetailResponse?> GetBySocialCardAsync(GetPersonBySocialCardRequest request, CancellationToken cancellationToken);
    Task UpdateLanguageNamesAsync(UpdatePersonNameRequest request, CancellationToken cancellationToken);
    Task<PersonDetailResponse> GetPersonDetailByIdAsync(Guid personId, CancellationToken cancellationToken);
    Task<PersonNameResponse?> GetNameBySocialCardAsync(GetPersonBySocialCardRequest request, CancellationToken cancellationToken);
}
