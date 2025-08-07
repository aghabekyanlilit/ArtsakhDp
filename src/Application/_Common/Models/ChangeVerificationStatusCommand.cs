using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Models;
public class ChangeVerificationStatusCommand
{
    public Guid EntityId { get; set; }
    public VerificationStatus NewStatus { get; set; }
    public string? Comment { get; set; }
}
