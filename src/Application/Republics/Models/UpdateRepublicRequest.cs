using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics.Models;
public class UpdateRepublicRequest
{
    public Guid Id { get; set; }
    public string Name { get; set; } 
    public RepublicType RepublicType { get; set; }
    public Language Language { get; set; }
}
