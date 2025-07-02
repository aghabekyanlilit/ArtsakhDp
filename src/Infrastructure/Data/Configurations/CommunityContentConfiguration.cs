using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class CommunityContentConfiguration : IEntityTypeConfiguration<CommunityContent>
{
    public void Configure(EntityTypeBuilder<CommunityContent> builder)
    {
        builder.HasIndex(x => x.CommunityId);
        builder.HasIndex(x => new { x.CommunityId, x.Language });
    }
}
