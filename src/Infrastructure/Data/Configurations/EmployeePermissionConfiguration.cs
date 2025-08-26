using ArtsakhApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ArtsakhApp.Infrastructure.Data.Configurations;
public class EmployeePermissionConfiguration : IEntityTypeConfiguration<EmployeePermission>
{
    public void Configure(EntityTypeBuilder<EmployeePermission> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.EmployeeProfile)
               .WithMany(u => u.Permissions)
               .HasForeignKey(x => x.EmployeeProfileId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.InformationType).IsRequired();
        builder.Property(x => x.ActionType).IsRequired();
    }
}
