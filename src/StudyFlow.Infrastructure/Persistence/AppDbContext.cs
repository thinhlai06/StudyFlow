using System.Reflection;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Platform;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Infrastructure.Persistence;

/// <summary>
/// DbContext duy nhat cua ung dung. Khong khai bao DbSet thu cong: dung <c>Set&lt;T&gt;()</c>; moi bang co mot
/// IEntityTypeConfiguration trong thu muc module cua no (ApplyConfigurationsFromAssembly).
/// Co lap (R1): moi entity thuoc BaseEntity tu dong co Global Query Filter theo OwnerId; SaveChanges gan OwnerId,
/// CreatedAt, UpdatedAt va chan viec doi OwnerId.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentOwner currentOwner, IClock clock)
    : DbContext(options), IUnitOfWork
{
    private static readonly MethodInfo ConfigureOwnedMethod =
        typeof(AppDbContext).GetMethod(nameof(ConfigureOwned), BindingFlags.NonPublic | BindingFlags.Instance)!;

    // EF doc thuoc tinh nay moi lan chay truy van, nen filter luon theo owner cua request hien tai.
    private Guid CurrentOwnerId => currentOwner.OwnerId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        // BaseEntity chi la lop co so cua C#, khong phai bang (tranh EF dung TPH).
        modelBuilder.Ignore<BaseEntity>();
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var clrType in modelBuilder.Model.GetEntityTypes()
                     .Select(t => t.ClrType)
                     .Where(t => typeof(BaseEntity).IsAssignableFrom(t))
                     .ToList())
        {
            ConfigureOwnedMethod.MakeGenericMethod(clrType).Invoke(this, [modelBuilder]);
        }

        CrossModuleRelationships.Apply(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampOwnedEntities();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampOwnedEntities();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    private void ConfigureOwned<T>(ModelBuilder modelBuilder)
        where T : BaseEntity
    {
        var entity = modelBuilder.Entity<T>();
        entity.Property(e => e.Id).ValueGeneratedNever();
        entity.Property(e => e.OwnerId).IsRequired();
        entity.Property(e => e.CreatedAt).IsRequired();
        entity.Property(e => e.UpdatedAt).IsRequired();
        entity.HasQueryFilter(e => e.OwnerId == CurrentOwnerId);
        entity.HasOne<Owner>().WithMany().HasForeignKey(e => e.OwnerId).OnDelete(DeleteBehavior.Cascade);
    }

    private void StampOwnedEntities()
    {
        var now = clock.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    var ownerId = currentOwner.OwnerId;
                    if (ownerId == Guid.Empty)
                    {
                        throw new InvalidOperationException(
                            $"Khong the luu {entry.Metadata.ClrType.Name}: request chua co khong gian (ICurrentOwner.OwnerId rong).");
                    }

                    entry.Property(e => e.OwnerId).CurrentValue = ownerId;
                    entry.Property(e => e.CreatedAt).CurrentValue = now;
                    entry.Property(e => e.UpdatedAt).CurrentValue = now;
                    break;

                case EntityState.Modified:
                    if (entry.Property(e => e.OwnerId).IsModified)
                    {
                        throw new InvalidOperationException(
                            $"Khong duoc doi OwnerId cua {entry.Metadata.ClrType.Name} (R1).");
                    }

                    entry.Property(e => e.CreatedAt).IsModified = false;
                    entry.Property(e => e.UpdatedAt).CurrentValue = now;
                    break;

                default:
                    break;
            }
        }
    }
}
