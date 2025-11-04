using ArtsakhApp.Application._Common.Models;

namespace ArtsakhApp.Application.VerificationStatusHistories.Models.Queries;
public class GetVerificationStatusHistoryByEntityIdQuery : PaginatedQuery
{
    public Guid EntityId { get; set; }
}
