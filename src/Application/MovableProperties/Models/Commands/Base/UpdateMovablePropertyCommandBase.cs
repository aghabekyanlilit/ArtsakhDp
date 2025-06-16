using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.MovableProperties.Models.Commands.Base;
public abstract class UpdateMovablePropertyCommandBase
{
    public Guid Id { get; set; }
    public MovablePropertyType Type { get; set; }
    public string Brand { get; set; }
    public string BodyType { get; set; }
    public DateTime? ReleaseDate { get; set; }
    public string VinCode { get; set; }
    public string RegistrationNumber { get; set; }
}
