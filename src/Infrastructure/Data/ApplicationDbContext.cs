using System.Data;
using System.Reflection;
using ArtsakhApp.Application.DbContexts;
using ArtsakhApp.Domain._Common;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Newtonsoft.Json;

namespace ArtsakhApp.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<User>, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    }
    
    private IDbContextTransaction? _currentTransaction;
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }

    public DbSet<Audit> Audits => Set<Audit>();
    public DbSet<Person> People => Set<Person>();
    public DbSet<Republic> Republics => Set<Republic>();
    public DbSet<RepublicContent> RepublicContents => Set<RepublicContent>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<ProvinceContent> ProvinceContents => Set<ProvinceContent>();
    public DbSet<Community> Communities => Set<Community>();
    public DbSet<CommunityContent> CommunityContents => Set<CommunityContent>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<PersonRelationship> PersonRelationships => Set<PersonRelationship>();
    public DbSet<FileMetadata> FileMetadataEntries => Set<FileMetadata>();
    public DbSet<PersonFile> PersonFiles => Set<PersonFile>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<BuildingFile> BuildingFiles => Set<BuildingFile>();
    public DbSet<AssetCoOwnership> AssetCoOwnerships => Set<AssetCoOwnership>();
    public DbSet<Land> Lands => Set<Land>();
    public DbSet<LandFile> LandFiles => Set<LandFile>();
    public DbSet<MovableProperty> MovableProperties => Set<MovableProperty>();
    public DbSet<MovablePropertyFile> MovablePropertyFiles => Set<MovablePropertyFile>();
    public DbSet<LegalPerson> LegalPeople => Set<LegalPerson>();
    public DbSet<LegalPersonFile> LegalPersonFiles => Set<LegalPersonFile>();
    public DbSet<EmployeePermission> EmployeePermissions => Set<EmployeePermission>();
    public DbSet<PreverifiedSocialCard> PreverifiedSocialCards => Set<PreverifiedSocialCard>();
    public DbSet<VerificationCode> VerificationCodes => Set<VerificationCode>();
    public DbSet<IdentityUserRole<string>> AspNetUserRoles => Set<IdentityUserRole<string>>();
    public DbSet<IdentityRole> AspNetRoles => Set<IdentityRole>();
    public DbSet<PersonTranslation> PersonTranslations => Set<PersonTranslation>();
    public new DbSet<User> Users => Set<User>();
    
    public  DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<TechnicalNotification> TechnicalNotifications => Set<TechnicalNotification>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<UserMessage> UserMessages => Set<UserMessage>();
    public DbSet<VerificationStatusHistory> VerificationStatusHistories => Set<VerificationStatusHistory>();
    public DbSet<EmployeeProfile> EmployeeProfiles => Set<EmployeeProfile>();
    public DbSet<PersonMergeHistory> PersonMergeHistories => Set<PersonMergeHistory>();
    public DbSet<ActionHistory> ActionHistories => Set<ActionHistory>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(true, cancellationToken);

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
       CancellationToken cancellationToken = default)
    {
        var auditEntries = OnBeforeSaveChanges();
        var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        await OnAfterSaveChanges(auditEntries);
        return result;
    }

    public async Task BeginTransactionAsync()
    {
        if (_currentTransaction != null)
        {
            return;
        }

        _currentTransaction = await base.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted)
            .ConfigureAwait(false);
    }

    public async Task CommitTransactionAsync()
    {
        try
        {
            await SaveChangesAsync().ConfigureAwait(false);

            _currentTransaction?.Commit();
        }
        catch
        {
            RollbackTransaction();
            throw;
        }
        finally
        {
            if (_currentTransaction != null)
            {
                _currentTransaction.Dispose();
                _currentTransaction = null;
            }
        }
    }

    private void RollbackTransaction()
    {
        try
        {
            _currentTransaction?.Rollback();
        }
        finally
        {
            if (_currentTransaction != null)
            {
                _currentTransaction.Dispose();
                _currentTransaction = null;
            }
        }
    }

    private List<AuditEntry> OnBeforeSaveChanges()
    {
        ChangeTracker.DetectChanges();
        var auditEntries = new List<AuditEntry>();
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is Audit ||
                entry.Entity.GetType().Name.StartsWith("OpenIddict") ||
                entry.State == EntityState.Detached ||
                entry.State == EntityState.Unchanged ||
                Attribute.IsDefined(entry.Entity.GetType(), typeof(IgnoreAuditAttribute)))
                continue;

            var auditEntry = new AuditEntry(entry);
            auditEntry.TableName = entry.Metadata.GetTableName() ?? string.Empty;
            auditEntries.Add(auditEntry);

            foreach (var property in entry.Properties)
            {
                if (property.IsTemporary)
                {
                    auditEntry.TemporaryProperties.Add(property);
                    continue;
                }

                string propertyName = property.Metadata.Name;

                if (property.Metadata.IsPrimaryKey())
                {
                    auditEntry.KeyValues[propertyName] = property.CurrentValue ?? DBNull.Value;
                    continue;
                }

                switch (entry.State)
                {
                    case EntityState.Added:
                        auditEntry.NewValues[propertyName] = property.CurrentValue ?? DBNull.Value;
                        break;

                    case EntityState.Deleted:
                        auditEntry.OldValues[propertyName] = property.OriginalValue ?? DBNull.Value;
                        break;

                    case EntityState.Modified:
                        if (property.IsModified)
                        {
                            auditEntry.OldValues[propertyName] = property.OriginalValue ?? DBNull.Value;
                            auditEntry.NewValues[propertyName] = property.CurrentValue ?? DBNull.Value;
                        }

                        break;
                }
            }
        }

        foreach (var auditEntry in auditEntries.Where(_ => !_.HasTemporaryProperties))
        {
            Audits.Add(auditEntry.ToAudit());
        }

        return auditEntries.Where(_ => _.HasTemporaryProperties).ToList();
    }

    private Task OnAfterSaveChanges(List<AuditEntry> auditEntries)
    {
        if (auditEntries == null || auditEntries.Count == 0)
            return Task.CompletedTask;

        foreach (var auditEntry in auditEntries)
        {
            foreach (var prop in auditEntry.TemporaryProperties)
            {
                if (prop.Metadata.IsPrimaryKey())
                {
                    auditEntry.KeyValues[prop.Metadata.Name] = prop.CurrentValue ?? DBNull.Value;
                }
                else
                {
                    auditEntry.NewValues[prop.Metadata.Name] = prop.CurrentValue ?? DBNull.Value;
                }
            }

            Audits.Add(auditEntry.ToAudit());
        }

        return base.SaveChangesAsync();
    }
}
