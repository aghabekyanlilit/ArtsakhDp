using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Republics.Models.Commands;
public class CreateRepublicCommand
{
    public List<ContentRequest> RepublicContents { get; set; }
}
