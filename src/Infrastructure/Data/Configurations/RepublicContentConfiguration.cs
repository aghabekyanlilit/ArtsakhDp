using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class RepublicContentConfiguration : IEntityTypeConfiguration<RepublicContent>
{
    public void Configure(EntityTypeBuilder<RepublicContent> builder)
    {
        builder.HasIndex(x => x.RepublicId);
        builder.HasIndex(x => new { x.RepublicId, x.Language });
    }
}
