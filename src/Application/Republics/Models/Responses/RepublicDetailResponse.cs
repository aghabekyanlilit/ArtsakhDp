using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Republics.Models.Responses;
public class RepublicDetailResponse
{
    public Guid Id { get; set; }
    public List<ContentRequest> RepublicContents { get; set; }
}
