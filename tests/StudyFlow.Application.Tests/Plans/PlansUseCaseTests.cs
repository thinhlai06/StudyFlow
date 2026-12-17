using StudyFlow.Application.Modules.Plans;
using StudyFlow.Application.Modules.Plans.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Application.Modules.Tasks.Ports;
using StudyFlow.Domain.Modules.Plans;

namespace StudyFlow.Application.Tests.Plans;

public sealed class PlansUseCaseTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    // 2026-12-17 18:00 UTC => 2026-12-18 01:00 in Asia/Ho_Chi_Minh.
    private static readonly DateTime NowUtc = new(2026, 12, 17, 18, 0, 0, DateTimeKind.Utc);
    private readonly FakePlanRepository repo = new();
    private readonly FakeSubjectLookup subjects = new();
    private readonly FakePlanTaskPort planTasks = new();
    private readonly FakeOwnerSettings settings = new(new OwnerSettingsDto("Minh", "Asia/Ho_Chi_Minh", 60, 10));
    private readonly FakeClock clock = new(NowUtc);

    [Fact]
    public async Task CreatePlan_ValidInput_PersistsAndReturnsDtoWithOwnerTimezoneMetrics()
    {
        var subjectId = Guid.NewGuid();
        subjects.Known.Add(subjectId);
        var useCase = new CreatePlan(repo, subjects, settings, clock);

        var input = new PlanInput("  Ôn thi Toán  ", "  4 đề mẫu  ",
            new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 20), "#2563eb", subjectId);

        var dto = await useCase.HandleAsync(input, Ct);

        Assert.Single(repo.Items);
        Assert.Equal("Ôn thi Toán", dto.Name);
        Assert.Equal("4 đề mẫu", dto.Goal);
        Assert.Equal("#2563EB", dto.ColorHex);
        Assert.Equal(subjectId, dto.SubjectId);
        Assert.Equal(0, dto.Progress.Total);
        Assert.Equal(0, dto.Progress.Percent);
        Assert.Equal(2, dto.DaysLeft); // 2026-12-20 - 2026-12-18
        Assert.False(dto.Overdue);
    }

    [Fact]
    public async Task CreatePlan_InvalidFieldsAndUnknownSubject_ThrowsValidationFailedWithoutSaving()
    {
        var useCase = new CreatePlan(repo, subjects, settings, clock);
        var input = new PlanInput("   ", new string('x', 501),
            new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 15), "#000000", Guid.NewGuid());

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.HandleAsync(input, Ct));

        foreach (var key in new[] { "name", "goal", "endDate", "colorHex", "subjectId" })
        {
            Assert.True(ex.Errors.ContainsKey(key), $"Missing validation key '{key}'");
        }

        Assert.Empty(repo.Items);
    }

    [Fact]
    public async Task ListPlans_ComputesProgressInBatch_AndDefaultsToZeroWhenTaskPortMissing()
    {
        var p1 = Plan.Create("Sớm", null, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 17), "#2563EB");
        var p2 = Plan.Create("Muộn", null, new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 25), "#059669");
        repo.Items.AddRange([p2, p1]);
        planTasks.Progress[p1.Id] = new PlanTaskProgress(3, 4);

        var listUseCase = new ListPlans(repo, settings, clock, planTasks);
        var list = await listUseCase.HandleAsync(Ct);

        Assert.Equal(2, list.Count);
        Assert.Equal(p1.Id, list[0].Id);
        Assert.Equal(75, list[0].Progress.Percent);
        Assert.Equal(-1, list[0].DaysLeft);
        Assert.True(list[0].Overdue);

        Assert.Equal(p2.Id, list[1].Id);
        Assert.Equal(0, list[1].Progress.Total);
        Assert.False(list[1].Overdue);

        var withoutTaskPort = new ListPlans(repo, settings, clock, null);
        var listFallback = await withoutTaskPort.HandleAsync(Ct);
        Assert.Equal(0, listFallback[0].Progress.Total);
        Assert.Equal(0, listFallback[0].Progress.Done);
    }

    [Fact]
    public async Task GetAndUpdatePlan_ReturnsUpdatedDto_AndThrowsNotFoundWhenMissing()
    {
        var plan = Plan.Create("Cũ", null, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 20), "#2563EB");
        repo.Items.Add(plan);
        planTasks.Progress[plan.Id] = new PlanTaskProgress(1, 2);

        var getUseCase = new GetPlan(repo, settings, clock, planTasks);
        var fetched = await getUseCase.HandleAsync(plan.Id, Ct);
        Assert.Equal(50, fetched.Progress.Percent);

        await Assert.ThrowsAsync<NotFoundException>(() => getUseCase.HandleAsync(Guid.NewGuid(), Ct));

        var updateUseCase = new UpdatePlan(repo, subjects, settings, clock, planTasks);
        var updated = await updateUseCase.HandleAsync(plan.Id,
            new PlanInput("Mới", "Mục tiêu mới", new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 22), "#DC2626", null), Ct);
        Assert.Equal("Mới", updated.Name);
        Assert.Equal("#DC2626", updated.ColorHex);
        Assert.Equal(50, updated.Progress.Percent);

        await Assert.ThrowsAsync<NotFoundException>(() => updateUseCase.HandleAsync(Guid.NewGuid(),
            new PlanInput("Mới", null, new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 22), "#DC2626", null), Ct));
    }

    [Fact]
    public async Task DeletePlan_RespectsKeepAndDeleteModes_AndRejectsInvalidMode()
    {
        var pKeep = Plan.Create("Giữ việc", null, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 20), "#2563EB");
        var pDelete = Plan.Create("Xóa việc", null, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 20), "#DC2626");
        repo.Items.AddRange([pKeep, pDelete]);

        var deleteUseCase = new DeletePlan(repo, planTasks);

        await Assert.ThrowsAsync<ValidationFailedException>(() => deleteUseCase.HandleAsync(pKeep.Id, "all", Ct));
        Assert.Equal(2, repo.Items.Count);

        await deleteUseCase.HandleAsync(pKeep.Id, null, Ct);
        Assert.DoesNotContain(pKeep.Id, planTasks.DeletedPlanIds);
        Assert.Single(repo.Items);

        await deleteUseCase.HandleAsync(pDelete.Id, "delete", Ct);
        Assert.Contains(pDelete.Id, planTasks.DeletedPlanIds);
        Assert.Empty(repo.Items);

        await Assert.ThrowsAsync<NotFoundException>(() => deleteUseCase.HandleAsync(Guid.NewGuid(), "keep", Ct));
    }

    [Fact]
    public async Task PlanLookup_ExistsAsync_ReflectsRepositoryState()
    {
        var plan = Plan.Create("Có mặt", null, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 20), "#2563EB");
        repo.Items.Add(plan);

        Assert.True(await repo.ExistsAsync(plan.Id, Ct));
        Assert.False(await repo.ExistsAsync(Guid.NewGuid(), Ct));
    }

    private sealed record FakeClock(DateTime UtcNow) : IClock;

    private sealed class FakeOwnerSettings(OwnerSettingsDto dto) : IOwnerSettings
    {
        public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken) => Task.FromResult(dto);
        public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeSubjectLookup : ISubjectLookup
    {
        public HashSet<Guid> Known { get; } = [];
        public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) => Task.FromResult(Known.Contains(subjectId));
        public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    private sealed class FakePlanTaskPort : IPlanTaskPort
    {
        public Dictionary<Guid, PlanTaskProgress> Progress { get; } = [];
        public List<Guid> DeletedPlanIds { get; } = [];

        public Task<IReadOnlyDictionary<Guid, PlanTaskProgress>> GetProgressByPlanIdsAsync(IEnumerable<Guid> planIds, CancellationToken ct)
        {
            IReadOnlyDictionary<Guid, PlanTaskProgress> result = planIds.Distinct()
                .Where(Progress.ContainsKey)
                .ToDictionary(id => id, id => Progress[id]);
            return Task.FromResult(result);
        }

        public Task DeleteByPlanAsync(Guid planId, CancellationToken ct)
        {
            DeletedPlanIds.Add(planId);
            Progress.Remove(planId);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePlanRepository : IPlanRepository, IPlanLookup
    {
        public List<Plan> Items { get; } = [];

        public Task<IReadOnlyList<Plan>> ListAsync(CancellationToken ct)
        {
            IReadOnlyList<Plan> ordered = Items.OrderBy(p => p.EndDate).ThenBy(p => p.StartDate).ThenBy(p => p.Id).ToList();
            return Task.FromResult(ordered);
        }

        public Task<Plan?> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.SingleOrDefault(p => p.Id == id));
        public Task<bool> ExistsAsync(Guid id, CancellationToken ct) => Task.FromResult(Items.Any(p => p.Id == id));
        public Task AddAsync(Plan plan, CancellationToken ct) { Items.Add(plan); return Task.CompletedTask; }
        public Task UpdateAsync(Plan plan, CancellationToken ct) => Task.CompletedTask;
        public Task DeleteAsync(Plan plan, CancellationToken ct) { Items.Remove(plan); return Task.CompletedTask; }
    }
}
