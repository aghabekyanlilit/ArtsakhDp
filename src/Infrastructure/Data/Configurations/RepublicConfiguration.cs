using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class RepublicConfiguration : IEntityTypeConfiguration<Republic>
{
    public void Configure(EntityTypeBuilder<Republic> builder)
    {
        //builder.Property(x => x.Name)
        //    .HasMaxLength(100)
        //    .IsRequired();

        //builder.HasIndex(x => x.Name)
        //    .IsUnique();
    }
}
