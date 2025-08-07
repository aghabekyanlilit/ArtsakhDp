using ArtsakhApp.Application._Common.Models;
using ArtsakhApp.Domain.Enums;

namespace ArtsakhApp.Application.VerificationStatusHistories.Models.Queries;
public class GetVerificationStatusHistoryByEntityIdQuery : PaginatedQuery
{
    public Guid EntityId { get; set; }
    public Language Language { get; set; }  
}
