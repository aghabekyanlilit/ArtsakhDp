using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class MovablePropertyConfiguration : IEntityTypeConfiguration<MovableProperty>
{
    public void Configure(EntityTypeBuilder<MovableProperty> builder)
    {
        builder
          .HasIndex(x => x.Code)
          .IsUnique()
          .HasFilter("\"Code\" != ''");

        builder
           .HasIndex(x => x.VinCode)
           .IsUnique()
           .HasFilter("\"VinCode\" IS NOT NULL");

        builder
           .HasIndex(x => x.RegistrationNumber)
           .IsUnique()
           .HasFilter("\"RegistrationNumber\" IS NOT NULL");
    }
}

