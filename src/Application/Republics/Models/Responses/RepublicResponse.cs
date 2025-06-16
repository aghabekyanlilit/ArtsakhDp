using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.Republics.Models.Responses;
public class RepublicResponse
{
    public Guid Id { get; set; }
    public string? Name { get; set; }
    public RepublicType RepublicType { get; set; }
    public DateTime? DisableTime { get; set; }
}
