using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ArtsakhApp.Infrastructure.Data.Interceptors;

public sealed class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        AddAuditEntries(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AddAuditEntries(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void AddAuditEntries(DbContext? context)
    {
        if (context == null) return;

        context.ChangeTracker.DetectChanges();

        var auditEntries = new List<AuditEntry>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is Audit ||
                entry.Entity.GetType().Name.StartsWith("OpenIddict") ||
                entry.State == EntityState.Detached ||
                entry.State == EntityState.Unchanged ||
                Attribute.IsDefined(entry.Entity.GetType(), typeof(IgnoreAuditAttribute)))
            {
                continue;
            }

            var auditEntry = new AuditEntry(entry)
            {
                TableName = entry.Metadata.GetTableName() ?? string.Empty
            };

            auditEntries.Add(auditEntry);

            foreach (var property in entry.Properties)
            {
                if (property.IsTemporary)
                {
                    auditEntry.TemporaryProperties.Add(property);
                    continue;
                }

                var propertyName = property.Metadata.Name;

                if (property.Metadata.IsPrimaryKey())
                {
                    auditEntry.KeyValues[propertyName] =
                        property.CurrentValue ?? DBNull.Value;
                    continue;
                }

                switch (entry.State)
                {
                    case EntityState.Added:
                        auditEntry.NewValues[propertyName] =
                            property.CurrentValue ?? DBNull.Value;
                        break;

                    case EntityState.Deleted:
                        auditEntry.OldValues[propertyName] =
                            property.OriginalValue ?? DBNull.Value;
                        break;

                    case EntityState.Modified:
                        if (property.IsModified)
                        {
                            auditEntry.OldValues[propertyName] =
                                property.OriginalValue ?? DBNull.Value;
                            auditEntry.NewValues[propertyName] =
                                property.CurrentValue ?? DBNull.Value;
                        }
                        break;
                }
            }
        }

        foreach (var auditEntry in auditEntries.Where(a => !a.HasTemporaryProperties))
        {
            context.Set<Audit>().Add(auditEntry.ToAudit());
        }
    }
}
