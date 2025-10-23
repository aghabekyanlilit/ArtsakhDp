using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;
using ArtsakhApp.Application.People.Models.Responses.Base;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.People.Models.Responses;
public class PersonDetailResponse : PersonDetailBaseResponse
{
    public FileMetadataResponse? ProfilePhoto { get; set; }
    public RelationshipType? RelationshipType { get; set; }
}
