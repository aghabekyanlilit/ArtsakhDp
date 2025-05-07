using System.Data;
using System.Reflection;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Newtonsoft.Json;

namespace ArtsakhApp.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<User>, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    private IDbContextTransaction? _currentTransaction;
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());

        builder.Entity<Person>(person =>
        {
            person.Property(x => x.RegistrationBrief)
                .HasColumnName("RegistrationBrief")
                .HasConversion(
                    entity => JsonConvert.SerializeObject(entity),
                    value => JsonConvert.DeserializeObject<AddressBrief>(value));

            person.Property(x => x.ResidentialBrief)
                .HasColumnName("ResidentialBrief")
                .HasConversion(
                    entity => JsonConvert.SerializeObject(entity),
                    value => JsonConvert.DeserializeObject<AddressBrief>(value));

            person.Property(x => x.BirthplaceBrief)
                .HasColumnName("BirthplaceBrief")
                .HasConversion(
                    entity => JsonConvert.SerializeObject(entity),
                    value => JsonConvert.DeserializeObject<AddressBrief>(value));
        });

        builder.Entity<PersonRelationship>(relationship =>
        {
            relationship.HasOne(pr => pr.FromPerson)
                .WithMany(p => p.RelationshipsFrom)
                .HasForeignKey(pr => pr.FromPersonId)
                .OnDelete(DeleteBehavior.Restrict);

            relationship.HasOne(pr => pr.ToPerson)
                .WithMany(p => p.RelationshipsTo)
                .HasForeignKey(pr => pr.ToPersonId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Building>(building =>
        {
            building.Property(x => x.RegistrationBrief)
                .HasColumnName("RegistrationBrief")
                .HasConversion(
                    entity => JsonConvert.SerializeObject(entity),
                    value => JsonConvert.DeserializeObject<AddressBrief>(value));
        });
    }

    public DbSet<Person> People => Set<Person>();
    public DbSet<Republic> Republics => Set<Republic>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<Community> Communities => Set<Community>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<PersonRelationship> PersonRelationships => Set<PersonRelationship>();
    public DbSet<FileBase> FileBases => Set<FileBase>();
    public DbSet<PersonFileBase> PersonFileBases => Set<PersonFileBase>();
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<BuildingFileBase> BuildingFileBases => Set<BuildingFileBase>();
    public DbSet<AssetCoOwnership> AssetCoOwnerships => Set<AssetCoOwnership>();

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await base.SaveChangesAsync(cancellationToken);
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
