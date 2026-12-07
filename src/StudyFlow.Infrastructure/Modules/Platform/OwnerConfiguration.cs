using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Infrastructure.Modules.Platform;

internal sealed class OwnerConfiguration : IEntityTypeConfiguration<Owner>
{
    public void Configure(EntityTypeBuilder<Owner> b)
    {
        b.ToTable("Owners");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TimeZone).HasMaxLength(64).IsRequired().HasDefaultValue(Owner.DefaultTimeZone);
        b.Property(x => x.DisplayName).HasMaxLength(50);
        b.Property(x => x.DailyGoalMin).HasDefaultValue((short)60);
        b.Property(x => x.StreakThresholdMin).HasDefaultValue((short)10);
    }
}
