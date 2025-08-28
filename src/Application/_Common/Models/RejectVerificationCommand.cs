namespace ArtsakhApp.Application._Common.Models;
public class RejectVerificationCommand
{
    public Guid EntityId { get; set; }
    public string? Comment { get; set; }
}
