using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class PreverifiedSocialCardConfiguration : IEntityTypeConfiguration<PreverifiedSocialCard>
{
    public void Configure(EntityTypeBuilder<PreverifiedSocialCard> builder)
    {
        builder.HasKey(e => e.SocialCard);

        builder.Property(e => e.SocialCard)
            .IsRequired()
            .HasMaxLength(10);
    }
}
