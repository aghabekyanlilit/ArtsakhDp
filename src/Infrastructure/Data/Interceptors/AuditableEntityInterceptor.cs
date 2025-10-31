using ArtsakhApp.Application.CurrentUsers;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ArtsakhApp.Infrastructure.Data.Interceptors;

public class AuditableEntityInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUserService _currentUserService;
    private readonly TimeProvider _dateTime;

    public AuditableEntityInterceptor(
        ICurrentUserService currentUserService,
        TimeProvider dateTime)
    {
        _currentUserService = currentUserService;
        _dateTime = dateTime;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public void UpdateEntities(DbContext? context)
    {
        if (context == null) return;

        foreach (var entry in context.ChangeTracker.Entries<BaseAuditableEntity>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified || entry.HasChangedOwnedEntities())
            {
                var utcNow = _dateTime.GetUtcNow();
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedBy = _currentUserService.Id;
                    entry.Entity.Created = utcNow;
                }
                entry.Entity.LastModifiedBy = _currentUserService.Id;
                entry.Entity.LastModified = utcNow;
            }
        }

        foreach (var personEntry in context.ChangeTracker.Entries<PersonTranslation>())
        {
            if (personEntry.State == EntityState.Added || personEntry.State == EntityState.Modified)
            {
                personEntry.Entity.FirstName = personEntry.Entity.FirstName is not null ? personEntry.Entity.FirstName.ToUpperInvariant() : string.Empty;
                personEntry.Entity.LastName = personEntry.Entity.LastName is not null ? personEntry.Entity.LastName.ToUpperInvariant() : string.Empty;
                personEntry.Entity.MiddleName = personEntry.Entity.MiddleName is not null ? personEntry.Entity.MiddleName.ToUpperInvariant() : string.Empty;
            }
        }

        foreach (var employeeEntry in context.ChangeTracker.Entries<EmployeeProfile>())
        {
            if (employeeEntry.State == EntityState.Added || employeeEntry.State == EntityState.Modified)
            {
                employeeEntry.Entity.FirstName = employeeEntry.Entity.FirstName is not null
                    ? employeeEntry.Entity.FirstName.ToUpperInvariant()
                    : string.Empty;

                employeeEntry.Entity.LastName = employeeEntry.Entity.LastName is not null
                    ? employeeEntry.Entity.LastName.ToUpperInvariant()
                    : string.Empty;

                employeeEntry.Entity.MiddleName = employeeEntry.Entity.MiddleName is not null
                    ? employeeEntry.Entity.MiddleName.ToUpperInvariant()
                    : string.Empty;
            }
        }
    }
}

public static class Extensions
{
    public static bool HasChangedOwnedEntities(this EntityEntry entry) =>
        entry.References.Any(r => 
            r.TargetEntry != null && 
            r.TargetEntry.Metadata.IsOwned() && 
            (r.TargetEntry.State == EntityState.Added || r.TargetEntry.State == EntityState.Modified));
}
