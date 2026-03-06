using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.Property(x => x.SocialCard)
            .HasMaxLength(10)
            .IsFixedLength(true)
            .IsRequired(true);

        builder.HasIndex(c => c.SocialCard)
            .IsUnique();

        builder.ToTable(t => t.HasCheckConstraint("CK_People_SocialCard_Length",
                "LENGTH(\"SocialCard\") = 10"));

        builder.HasOne(x => x.OwnerPerson)
            .WithMany()
            .HasForeignKey(x => x.OwnerPersonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

