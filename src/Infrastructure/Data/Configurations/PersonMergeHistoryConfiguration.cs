using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class PersonMergeHistoryConfiguration : IEntityTypeConfiguration<PersonMergeHistory>
{
    public void Configure(EntityTypeBuilder<PersonMergeHistory> builder)
    {
        builder.HasOne(x => x.MergedPerson)
            .WithMany()
            .HasForeignKey(x => x.MergedPersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.RetainedPerson)
            .WithMany()
            .HasForeignKey(x => x.RetainedPersonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.MergedByUser)
            .WithMany()
            .HasForeignKey(x => x.MergedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

