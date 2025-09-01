using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.Republics.Models.Commands;
public class UpdateRepublicCommand
{
    public Guid Id { get; set; }
    public List<ContentRequest> RepublicContents { get; set; }
}
