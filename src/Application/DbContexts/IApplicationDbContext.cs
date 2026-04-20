using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Domain.Entities.Chatting;
using Microsoft.AspNetCore.Identity;

namespace ArtsakhApp.Application.DbContexts;

public interface IApplicationDbContext
{
    DbSet<Audit> Audits { get; }
    DbSet<Person> People { get; }
    DbSet<Republic> Republics { get; }
    DbSet<RepublicContent> RepublicContents { get; }
    DbSet<Province> Provinces { get; }
    DbSet<ProvinceContent> ProvinceContents { get; }
    DbSet<Community> Communities { get; }
    DbSet<CommunityContent> CommunityContents { get; }
    DbSet<Address> Addresses { get; }
    DbSet<PersonRelationship> PersonRelationships { get; }
    DbSet<FileMetadata> FileMetadataEntries { get; }
    DbSet<PersonFile> PersonFiles { get; }
    DbSet<Building> Buildings { get; }
    DbSet<BuildingFile> BuildingFiles { get; }
    DbSet<AssetCoOwnership> AssetCoOwnerships { get; }
    DbSet<Land> Lands { get; }
    DbSet<LandFile> LandFiles { get; }
    DbSet<MovableProperty> MovableProperties { get; }
    DbSet<MovablePropertyFile> MovablePropertyFiles { get; }
    DbSet<LegalPerson> LegalPeople { get; }
    DbSet<LegalPersonFile> LegalPersonFiles { get; }
    DbSet<EmployeePermission> EmployeePermissions { get; }
    DbSet<PreverifiedSocialCard> PreverifiedSocialCards { get; }
    DbSet<VerificationCode> VerificationCodes { get; }
    DbSet<IdentityUserRole<string>> AspNetUserRoles { get; }
    DbSet<IdentityRole> AspNetRoles { get; }
    DbSet<PersonTranslation> PersonTranslations { get; }
    DbSet<User> Users { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<UserNotification> UserNotifications { get; }
    DbSet<VerificationStatusHistory> VerificationStatusHistories { get; }
    DbSet<EmployeeProfile> EmployeeProfiles { get; }
    DbSet<PersonMergeHistory> PersonMergeHistories { get; }
    DbSet<ActionHistory> ActionHistories { get; }
    DbSet<Conversation> Conversations { get; }
    DbSet<ConversationParticipant> ConversationParticipants { get; }
    DbSet<ChatMessage> ChatMessages { get; }
    DbSet<UserBlock> UserBlocks { get; }
    DbSet<NewsItem> NewsItems { get; }
    DbSet<NewsVersion> NewsVersions { get; }
    DbSet<NewsTranslation> NewsTranslations { get; }
    DbSet<NewsAdditionalImage> NewsAdditionalImages { get; }
    DbSet<NewsPdf> NewsPdfs { get; }
    DbSet<T> Set<T>() where T : class;
    Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker ChangeTracker { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
}
