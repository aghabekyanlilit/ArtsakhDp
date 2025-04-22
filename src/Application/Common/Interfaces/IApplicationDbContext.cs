
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Person> People { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
