using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics.Models;
public class CreateRepublicRequest
{
    public RepublicType RepublicType { get; set; }
    public List<ContentRequest> RepublicContents { get; set; }
}
