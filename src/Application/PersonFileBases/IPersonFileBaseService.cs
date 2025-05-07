using ArtsakhApp.Application.PersonFileBases.Models;

namespace ArtsakhApp.Application.PersonFileBases;
public interface IPersonFileBaseService
{
    Task CreatePersonFileBasesAsync(CreatePersonFileBasesRequest request, CancellationToken cancellationToken);
}
