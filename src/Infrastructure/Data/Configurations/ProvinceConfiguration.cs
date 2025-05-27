using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class ProvinceConfiguration : IEntityTypeConfiguration<Province>
{
    public void Configure(EntityTypeBuilder<Province> builder)
    {
        //builder.Property(p => p.Name)
        //    .HasMaxLength(100);

        builder.HasOne(p => p.Republic)
            .WithMany()
            .HasForeignKey(p => p.RepublicId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired(true);
    }
}

