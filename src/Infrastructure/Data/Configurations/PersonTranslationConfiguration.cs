using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class PersonTranslationConfiguration : IEntityTypeConfiguration<PersonTranslation>
{
    public void Configure(EntityTypeBuilder<PersonTranslation> builder)
    {
        builder.Property(t => t.Firstname)
            .HasMaxLength(40);
        builder.Property(t => t.Lastname)
            .HasMaxLength(40);
        builder.Property(t => t.Middlename)
           .HasMaxLength(40);

        builder.HasIndex(t => new { t.PersonId, t.Language })
          .IsUnique();
    }
}

