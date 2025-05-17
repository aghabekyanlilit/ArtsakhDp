using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class PersonConfiguration : IEntityTypeConfiguration<Person>
{
    public void Configure(EntityTypeBuilder<Person> builder)
    {
        builder.Property(t => t.Firstname)
            .HasMaxLength(40);
        builder.Property(t => t.Lastname)
            .HasMaxLength(40);
        builder.Property(t => t.Middlename)
           .HasMaxLength(40);
        // builder.Property(t => t.PhoneNumber)
        //     .HasMaxLength(20);

        builder.Property(c => c.SocialCard)
            .HasMaxLength(10)
            .IsFixedLength(true)
            .IsRequired();

        builder.HasIndex(c => c.SocialCard)
            .IsUnique();

        builder.Property(x => x.RegistrationBrief)
                .HasColumnName("RegistrationBrief")
                .HasConversion(
                    entity => JsonConvert.SerializeObject(entity),
                    value => JsonConvert.DeserializeObject<AddressBrief>(value));

        builder.Property(x => x.ResidentialBrief)
            .HasColumnName("ResidentialBrief")
            .HasConversion(
                entity => JsonConvert.SerializeObject(entity),
                value => JsonConvert.DeserializeObject<AddressBrief>(value));

        builder.Property(x => x.BirthplaceBrief)
            .HasColumnName("BirthplaceBrief")
            .HasConversion(
                entity => JsonConvert.SerializeObject(entity),
                value => JsonConvert.DeserializeObject<AddressBrief>(value));
    }
}

