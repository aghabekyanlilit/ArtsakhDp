using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class LegalPersonConfiguration : IEntityTypeConfiguration<LegalPerson>
{
    public void Configure(EntityTypeBuilder<LegalPerson> builder)
    {
        builder
         .HasIndex(x => x.Code)
         .IsUnique()
         .HasFilter("\"Code\" != ''");

        builder
           .HasIndex(x => x.TaxNumber)
           .IsUnique()
           .HasFilter("\"TaxNumber\" IS NOT NULL");

        builder
           .HasIndex(x => x.RegistrationNumber)
           .IsUnique()
           .HasFilter("\"RegistrationNumber\" IS NOT NULL");
    }
}

