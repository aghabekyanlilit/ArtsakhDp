using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class PersonTranslationConfiguration : IEntityTypeConfiguration<PersonTranslation>
{
    public void Configure(EntityTypeBuilder<PersonTranslation> builder)
    {
        builder.Property(t => t.FirstName)
            .HasMaxLength(50);
        builder.Property(t => t.LastName)
            .HasMaxLength(50);
        builder.Property(t => t.LastName)
           .HasMaxLength(50);

        builder.HasIndex(t => new { t.PersonId, t.Language })
          .IsUnique();
    }
}

