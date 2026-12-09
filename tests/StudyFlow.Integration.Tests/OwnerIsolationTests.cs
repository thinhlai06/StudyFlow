using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Domain.Modules.Platform;
using StudyFlow.Domain.Modules.Subjects;
using StudyFlow.Domain.Modules.Tasks;
using StudyFlow.Domain.SharedKernel;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Integration.Tests;

/// <summary>
/// Khuon cho moi US co du lieu moi (R1): hai khong gian khong thay du lieu cua nhau.
/// Cac test moi: sao chep <see cref="TwoOwners_DoNotSeeEachOthersData"/> va doi entity.
/// </summary>
public sealed class OwnerIsolationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static readonly DateTime Now = new(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc);

    private async Task<Guid> NewOwnerAsync()
    {
        var id = Guid.NewGuid();
        await using var context = db.CreateContext(Guid.Empty, Now);
        context.Set<Owner>().Add(new Owner(id, Now));
        await context.SaveChangesAsync();
        return id;
    }

    [Fact]
    public async Task TwoOwners_DoNotSeeEachOthersData()
    {
        var alice = await NewOwnerAsync();
        var bob = await NewOwnerAsync();

        await using (var asAlice = db.CreateContext(alice, Now))
        {
            asAlice.Set<Subject>().Add(new Subject("Toan", "#2563EB"));
            await asAlice.SaveChangesAsync();
        }

        await using (var asBob = db.CreateContext(bob, Now))
        {
            Assert.Empty(await asBob.Set<Subject>().ToListAsync());
            asBob.Set<Subject>().Add(new Subject("Toan", "#059669")); // cung ten o khong gian khac van duoc
            await asBob.SaveChangesAsync();
            Assert.Single(await asBob.Set<Subject>().ToListAsync());
        }

        await using var again = db.CreateContext(alice, Now);
        var aliceSubjects = await again.Set<Subject>().ToListAsync();
        Assert.Single(aliceSubjects);
        Assert.Equal("#2563EB", aliceSubjects[0].ColorHex);
    }

    [Fact]
    public async Task OtherOwnersRow_CannotBeFoundById()
    {
        var alice = await NewOwnerAsync();
        var bob = await NewOwnerAsync();
        Guid subjectId;
        await using (var asAlice = db.CreateContext(alice, Now))
        {
            var subject = new Subject("Ly", "#7C3AED");
            asAlice.Set<Subject>().Add(subject);
            await asAlice.SaveChangesAsync();
            subjectId = subject.Id;
        }

        await using var asBob = db.CreateContext(bob, Now);

        Assert.Null(await asBob.Set<Subject>().FindAsync(subjectId));
        Assert.Null(await asBob.Set<Subject>().FirstOrDefaultAsync(s => s.Id == subjectId));
    }

    [Fact]
    public async Task NoOwner_SeesNothingAndCannotWrite()
    {
        var alice = await NewOwnerAsync();
        await using (var asAlice = db.CreateContext(alice, Now))
        {
            asAlice.Set<Subject>().Add(new Subject("Hoa", "#D97706"));
            await asAlice.SaveChangesAsync();
        }

        await using var anonymous = db.CreateContext(Guid.Empty, Now);

        Assert.Empty(await anonymous.Set<Subject>().ToListAsync());
        anonymous.Set<Subject>().Add(new Subject("Van", "#DB2777"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => anonymous.SaveChangesAsync());
    }

    [Fact]
    public void EveryOwnedEntity_HasQueryFilterAndOwnerFirstIndexes()
    {
        using var context = db.CreateContext(Guid.NewGuid(), Now);
        var owned = context.Model.GetEntityTypes().Where(t => typeof(BaseEntity).IsAssignableFrom(t.ClrType)).ToList();

        Assert.Equal(10, owned.Count); // moi bang tru Owners
        foreach (var entityType in owned)
        {
            Assert.True(entityType.GetDeclaredQueryFilters().Count > 0, $"{entityType.ClrType.Name} thieu Global Query Filter");
            foreach (var index in entityType.GetIndexes().Where(i => i.Properties[0].Name != nameof(BaseEntity.OwnerId)))
            {
                // Chi cho phep index khong bat dau bang OwnerId neu la index cua khoa ngoai do EF tu tao.
                Assert.True(
                    entityType.GetForeignKeys().Any(fk => fk.Properties.SequenceEqual(index.Properties)),
                    $"Index {entityType.ClrType.Name}({string.Join(',', index.Properties.Select(p => p.Name))}) phai bat dau bang OwnerId");
            }
        }
    }

    [Fact]
    public async Task Save_AssignsOwnerAndTimestamps()
    {
        var alice = await NewOwnerAsync();
        var later = Now.AddHours(2);
        Guid id;
        await using (var create = db.CreateContext(alice, Now))
        {
            var list = new TaskList("Viec cua toi", "#4F46E5");
            create.Set<TaskList>().Add(list);
            await create.SaveChangesAsync();
            id = list.Id;
            Assert.Equal(alice, list.OwnerId);
            Assert.Equal(Now, list.CreatedAt);
            Assert.Equal(Now, list.UpdatedAt);
        }

        await using var update = db.CreateContext(alice, later);
        var loaded = await update.Set<TaskList>().SingleAsync(l => l.Id == id);
        update.Entry(loaded).Property(l => l.Name).CurrentValue = "Doi ten";
        await update.SaveChangesAsync();

        Assert.Equal(Now, loaded.CreatedAt);
        Assert.Equal(later, loaded.UpdatedAt);
    }

    [Fact]
    public async Task Save_RejectsChangingOwnerId()
    {
        var alice = await NewOwnerAsync();
        var bob = await NewOwnerAsync();
        await using var context = db.CreateContext(alice, Now);
        var subject = new Subject("Su", "#0891B2");
        context.Set<Subject>().Add(subject);
        await context.SaveChangesAsync();

        context.Entry(subject).Property(nameof(BaseEntity.OwnerId)).CurrentValue = bob;

        await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task DeletingOwner_CascadesToAllOfItsData()
    {
        var alice = await NewOwnerAsync();
        await using (var asAlice = db.CreateContext(alice, Now))
        {
            var deck = new Deck("IELTS");
            asAlice.Set<Deck>().Add(deck);
            asAlice.Set<Card>().Add(new Card(deck.Id, "front", "back", Now));
            asAlice.Set<Subject>().Add(new Subject("Anh", "#059669"));
            await asAlice.SaveChangesAsync();
        }

        await using (var admin = db.CreateContext(Guid.Empty, Now))
        {
            await admin.Set<Owner>().Where(o => o.Id == alice).ExecuteDeleteAsync();
        }

        await using var check = db.CreateContext(alice, Now);
        Assert.Empty(await check.Set<Subject>().ToListAsync());
        Assert.Empty(await check.Set<Deck>().ToListAsync());
        Assert.Empty(await check.Set<Card>().ToListAsync());
    }

    [Fact]
    public async Task DeletingSubject_KeepsStudyLogAndClearsSubjectId()
    {
        var alice = await NewOwnerAsync();
        Guid subjectId;
        await using (var create = db.CreateContext(alice, Now))
        {
            var subject = new Subject("Toan", "#2563EB");
            create.Set<Subject>().Add(subject);
            await create.SaveChangesAsync();
            subjectId = subject.Id;
            var log = new StudyLog(StudyLogType.Focus, 25, Now, "session-1");
            create.Entry(log).Property("SubjectId").CurrentValue = subjectId;
            create.Set<StudyLog>().Add(log);
            await create.SaveChangesAsync();
        }

        await using (var delete = db.CreateContext(alice, Now))
        {
            delete.Set<Subject>().Remove(await delete.Set<Subject>().SingleAsync(s => s.Id == subjectId));
            await delete.SaveChangesAsync();
        }

        await using var check = db.CreateContext(alice, Now);
        var remaining = await check.Set<StudyLog>().SingleAsync();
        Assert.Null(remaining.SubjectId);
    }

    [Fact]
    public async Task StudyLog_SessionKeyIsUniquePerOwnerOnly()
    {
        var alice = await NewOwnerAsync();
        var bob = await NewOwnerAsync();

        await using (var asAlice = db.CreateContext(alice, Now))
        {
            asAlice.Set<StudyLog>().Add(new StudyLog(StudyLogType.Focus, 25, Now, "same-key"));
            await asAlice.SaveChangesAsync();
        }

        await using (var asBob = db.CreateContext(bob, Now))
        {
            asBob.Set<StudyLog>().Add(new StudyLog(StudyLogType.Focus, 25, Now, "same-key"));
            await asBob.SaveChangesAsync(); // khac khong gian: duoc
        }

        await using var duplicate = db.CreateContext(alice, Now);
        duplicate.Set<StudyLog>().Add(new StudyLog(StudyLogType.Focus, 10, Now, "same-key"));
        await Assert.ThrowsAsync<DbUpdateException>(() => duplicate.SaveChangesAsync());
    }

    [Fact]
    public async Task Database_RejectsInvalidColorAndMinutes()
    {
        var alice = await NewOwnerAsync();

        await using (var badColor = db.CreateContext(alice, Now))
        {
            badColor.Set<Subject>().Add(new Subject("Hoa", "red"));
            await Assert.ThrowsAsync<DbUpdateException>(() => badColor.SaveChangesAsync());
        }

        await using var badMinutes = db.CreateContext(alice, Now);
        var log = badMinutes.Set<StudyLog>().Add(new StudyLog(StudyLogType.Focus, 240, Now, "too-long"));
        // Set the invalid value through EF so the database constraint itself is exercised.
        log.Property(entry => entry.Minutes).CurrentValue = 241;
        var failure = await Assert.ThrowsAsync<DbUpdateException>(() => badMinutes.SaveChangesAsync());
        var databaseError = Assert.IsType<PostgresException>(failure.InnerException);
        Assert.Equal(PostgresErrorCodes.CheckViolation, databaseError.SqlState);
        Assert.Equal("CK_StudyLogs_Minutes", databaseError.ConstraintName);
    }

    [Fact]
    public void Model_HasNoPendingChangesComparedToMigrations()
    {
        using var context = db.CreateContext(Guid.NewGuid(), Now);

        Assert.False(
            context.Database.HasPendingModelChanges(),
            "Model da doi nhung chua co migration. Chay: dotnet ef migrations add <Ten> (xem docs/runbooks/local-dev.md).");
    }
}
