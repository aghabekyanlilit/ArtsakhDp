using ArtsakhApp.Application.FileBases.Responses;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Buildings.Responses;
public class BuildingResponse
{
    public Guid Id { get; set; }
    public BuildingType BuildingType { get; set; }
    public decimal Area { get; set; }
    public AddressBrief? RegistrationBrief { get; set; }
    public string CertificateNumber { get; set; }
    public string CertificateDetails { get; set; }
    public List<FileMetadataResponse> FileBases { get; set; }
}
