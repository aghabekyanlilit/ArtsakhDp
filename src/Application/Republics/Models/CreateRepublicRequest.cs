using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics.Models;
public class CreateRepublicRequest
{
    public string? Name { get; set; }
    public RepublicType RepublicType { get; set; }
}
