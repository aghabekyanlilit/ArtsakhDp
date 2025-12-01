using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationStatusHistories.Models.Responses;
public class VerificationStatusHistoryResponse
{
    public VerificationStatus OldStatus { get; set; }
    public VerificationStatus NewStatus { get; set; }
    public string? Comment { get; set; }
    public string ChangedByUser { get; set; }
    public string ChangedByUserEmail { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
