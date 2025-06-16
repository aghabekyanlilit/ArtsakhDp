using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application._Common.Models;
public class ChangeVerificationStatusCommand
{
    public Guid Id { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
}
