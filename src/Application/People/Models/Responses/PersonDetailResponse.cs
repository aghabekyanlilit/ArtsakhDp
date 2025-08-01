using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;

namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonDetailResponse : PersonDetailBaseResponse
{
    public FileMetadataResponse? ProfilePhoto { get; set; }
}
