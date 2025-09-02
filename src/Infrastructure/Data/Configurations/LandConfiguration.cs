using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class LandConfiguration : IEntityTypeConfiguration<Land>
{
    public void Configure(EntityTypeBuilder<Land> builder)
    {
        builder
         .HasIndex(x => x.Code)
         .IsUnique()
         .HasFilter("\"Code\" != ''");

        builder
           .HasIndex(x => x.CertificateNumber)
           .IsUnique()
           .HasFilter("\"CertificateNumber\" IS NOT NULL");
    }
}
