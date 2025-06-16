using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Communities.Models.Commands;
public class CreateCommunityCommand
{
    public Guid ProvinceId { get; set; }
    public CommunityType CommunityType { get; set; }
    public List<ContentRequest> CommunityContents { get; set; }
}

