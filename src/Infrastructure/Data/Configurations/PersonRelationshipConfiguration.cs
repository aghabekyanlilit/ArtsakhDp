using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class PersonRelationshipConfiguration : IEntityTypeConfiguration<PersonRelationship>
{
    public void Configure(EntityTypeBuilder<PersonRelationship> builder)
    {
        builder.HasOne(pr => pr.FromPerson)
               .WithMany(p => p.RelationshipsFrom)
               .HasForeignKey(pr => pr.FromPersonId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(pr => pr.ToPerson)
            .WithMany(p => p.RelationshipsTo)
            .HasForeignKey(pr => pr.ToPersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

