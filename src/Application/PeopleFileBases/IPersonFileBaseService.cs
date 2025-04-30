using ArtsakhApp.Application.PeopleFileBases.Models;

namespace ArtsakhApp.Application.PeopleFileBases;
public interface IPersonFileBaseService
{
    Task CreatePersonFileBaseAsync(CreatePersonFileBaseRequest request, CancellationToken cancellationToken);
}
