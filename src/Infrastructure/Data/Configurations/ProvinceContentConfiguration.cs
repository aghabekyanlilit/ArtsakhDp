using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class ProvinceContentConfiguration : IEntityTypeConfiguration<ProvinceContent>
{
    public void Configure(EntityTypeBuilder<ProvinceContent> builder)
    {
        builder.HasIndex(x => x.ProvinceId);
        builder.HasIndex(x => new { x.ProvinceId, x.Language });
    }
}
