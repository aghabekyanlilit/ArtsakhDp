using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics.Models.Commands;
public class CreateRepublicCommand
{
    public RepublicType RepublicType { get; set; }
    public List<ContentRequest> RepublicContents { get; set; }
}
