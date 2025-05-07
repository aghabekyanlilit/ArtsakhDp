
using ArtsakhApp.Domain.Entities;

namespace ArtsakhApp.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Person> People { get; }
    DbSet<Republic> Republics { get; }
    DbSet<Province> Provinces { get; }
    DbSet<Community> Communities { get; }
    DbSet<Address> Addresses { get; }
    DbSet<PersonRelationship> PersonRelationships { get; }
    DbSet<FileBase> FileBases { get; }
    DbSet<PersonFileBase> PersonFileBases { get; }
    DbSet<Building> Buildings { get; }
    DbSet<BuildingFileBase> BuildingFileBases { get; }
    DbSet<AssetCoOwnership> AssetCoOwnerships { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
}
