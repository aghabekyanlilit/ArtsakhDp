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
    public DbSet<UserNotification> UserNotifications => Set<UserNotification>();
    public DbSet<VerificationStatusHistory> VerificationStatusHistories => Set<VerificationStatusHistory>();
    public DbSet<EmployeeProfile> EmployeeProfiles => Set<EmployeeProfile>();
    public DbSet<PersonMergeHistory> PersonMergeHistories => Set<PersonMergeHistory>();
    public DbSet<ActionHistory> ActionHistories => Set<ActionHistory>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<NewsItem> NewsItems => Set<NewsItem>();
    public DbSet<NewsTranslation> NewsTranslations => Set<NewsTranslation>();
    public DbSet<NewsAdditionalImage> NewsAdditionalImages => Set<NewsAdditionalImage>();
    public DbSet<NewsPdf> NewsPdfs => Set<NewsPdf>();
    public DbSet<NewsVersion> NewsVersions => Set<NewsVersion>();

    public override Task<int> SaveChangesAsync(
         CancellationToken cancellationToken = default)
    {
        return base.SaveChangesAsync(cancellationToken);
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
}
