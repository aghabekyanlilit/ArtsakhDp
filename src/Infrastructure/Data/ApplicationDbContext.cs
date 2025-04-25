using System.Reflection;
using System.Reflection.Emit;
using ArtsakhApp.Application.Common.Interfaces;
using ArtsakhApp.Domain.Entities;
using ArtsakhApp.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace ArtsakhApp.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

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
    }

    public DbSet<Person> People => Set<Person>();
    public DbSet<Republic> Republics => Set<Republic>();
    public DbSet<Province> Provinces => Set<Province>();
    public DbSet<Community> Communities => Set<Community>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<PersonRelationship> PersonRelationships => Set<PersonRelationship>();
}
