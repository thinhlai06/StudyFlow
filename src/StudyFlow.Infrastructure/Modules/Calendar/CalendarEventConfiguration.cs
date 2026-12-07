using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Infrastructure.Modules.Calendar;

internal sealed class CalendarEventConfiguration : IEntityTypeConfiguration<CalendarEvent>
{
    public void Configure(EntityTypeBuilder<CalendarEvent> b)
    {
        b.ToTable("CalendarEvents", t => t.HasCheckConstraint("CK_CalendarEvents_EndAfterStart", "\"EndUtc\" >= \"StartUtc\""));
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.AllDay).HasDefaultValue(false);
        b.Property(x => x.Rrule).HasMaxLength(200);
        b.Property(x => x.Note).HasMaxLength(2000);
        b.HasIndex(x => new { x.OwnerId, x.StartUtc });
        b.HasIndex(x => new { x.OwnerId, x.PlanId });
    }
}
