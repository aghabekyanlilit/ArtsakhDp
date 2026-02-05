using ArtsakhApp.Application.FileMetadataEntries.Models.Responses;

namespace ArtsakhApp.Application.People.Models.Responses;

public class PersonNamePhotoResponse
{
    public string FullName { get; set; } 
    public FileMetadataResponse? ProfilePhoto { get; set; }
}
