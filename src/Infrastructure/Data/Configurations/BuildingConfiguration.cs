using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class BuildingConfiguration : IEntityTypeConfiguration<Building>
{
    public void Configure(EntityTypeBuilder<Building> builder)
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

