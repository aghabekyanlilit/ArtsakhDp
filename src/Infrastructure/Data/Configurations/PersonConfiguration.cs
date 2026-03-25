using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.Property(x => x.SocialCard)
            .HasMaxLength(20)
            .IsFixedLength(false)
            .IsRequired(false);

        builder.HasIndex(c => c.SocialCard)
            .IsUnique()
            .HasFilter("\"SocialCard\" IS NOT NULL");

        // Removed strict length constraint to allow for merged person social card formats

        builder.HasOne(x => x.OwnerPerson)
            .WithMany()
            .HasForeignKey(x => x.OwnerPersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.MergedToPerson)
            .WithMany()
            .HasForeignKey(x => x.MergedToPersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

