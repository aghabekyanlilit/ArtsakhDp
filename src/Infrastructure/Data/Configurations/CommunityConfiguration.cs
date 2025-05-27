using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class CommunityConfiguration : IEntityTypeConfiguration<Community>
{
    public void Configure(EntityTypeBuilder<Community> builder)
    {
        //builder.Property(p => p.Name)
        //    .HasMaxLength(100);

        builder.HasOne(p => p.Province)
            .WithMany()
            .HasForeignKey(p => p.ProvinceId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(true);
    }
}

