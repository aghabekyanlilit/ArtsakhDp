using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace ArtsakhApp.Infrastructure.Data.Configurations;

public class NewsItemConfiguration : IEntityTypeConfiguration<NewsItem>
{
    public void Configure(EntityTypeBuilder<NewsItem> builder)
    {
        builder.HasMany(x => x.Versions)
            .WithOne(x => x.NewsItem)
            .HasForeignKey(x => x.NewsItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.CurrentPublishedVersion)
            .WithMany()
            .HasForeignKey(x => x.CurrentPublishedVersionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class NewsConfiguration : IEntityTypeConfiguration<NewsVersion>
{
    public void Configure(EntityTypeBuilder<NewsVersion> builder)
    {
        builder.HasOne(x => x.NewsItem)
            .WithMany(x => x.Versions)
            .HasForeignKey(x => x.NewsItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.MainImage)
            .WithMany()
            .HasForeignKey(x => x.MainImageId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(x => x.Translations)
            .WithOne(x => x.NewsVersion)
            .HasForeignKey(x => x.NewsVersionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.AdditionalImages)
            .WithOne(x => x.NewsVersion)
            .HasForeignKey(x => x.NewsVersionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Pdfs)
            .WithOne(x => x.NewsVersion)
            .HasForeignKey(x => x.NewsVersionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class NewsTranslationConfiguration : IEntityTypeConfiguration<NewsTranslation>
{
    public void Configure(EntityTypeBuilder<NewsTranslation> builder)
    {
        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.Description)
            .IsRequired();
    }
}

public class NewsAdditionalImageConfiguration : IEntityTypeConfiguration<NewsAdditionalImage>
{
    public void Configure(EntityTypeBuilder<NewsAdditionalImage> builder)
    {
        builder.HasOne(x => x.FileMetadata)
            .WithMany()
            .HasForeignKey(x => x.FileMetadataId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class NewsPdfConfiguration : IEntityTypeConfiguration<NewsPdf>
{
    public void Configure(EntityTypeBuilder<NewsPdf> builder)
    {
        builder.HasOne(x => x.FileMetadata)
            .WithMany()
            .HasForeignKey(x => x.FileMetadataId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
