using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Application.FileMetadataEntries.Models.Commands;
using ArtsakhApp.Application.People.Models.Commands.Create;
using ArtsakhApp.Application.People.Models.Commands.Shared;
using ArtsakhApp.Application.People.Models.Commands.Update;
using ArtsakhApp.Application.People.Models.Commands.UpsertTranslations;
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.People.Commands;
public interface IPersonCommandService
{
    //creation
    Task<(Guid personId, string socialCard, bool created, bool updated)> StartPersonProfileAsync(PersonBasicCommand request, CancellationToken cancellationToken); // phase 1
    Task<(Guid PersonId, string DisplayName)> CreateFamilyMemberAsync(UpsertFamilyMemberCommand request, List<CreateFileMetadataCommand> createFileMetadataRequests, Guid? ownerPersonId, CancellationToken cancellationToken);

    //update
    Task UpdateBasicInfo(Person person, PersonBasicCommand request, CancellationToken cancellationToken);
    Task<string> UpdatePersonAsync(UpdatePersonCommand request, CancellationToken cancellationToken);
    Task UpdateLanguageNamesAsync(UpdatePersonNameCommand request, CancellationToken cancellationToken);
    Task ChangeVerificationStatusAsync(ChangeVerificationStatusCommand request, CancellationToken cancellationToken);
    Task UpsertPersonTranslationsAsync(UpsertPersonTranslationsCommand request, CancellationToken cancellationToken);

    //delete
    Task DeleteIfOrphanAsync(Guid personId, CancellationToken cancellationToken);
}
