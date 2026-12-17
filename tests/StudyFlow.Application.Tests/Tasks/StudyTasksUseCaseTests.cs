using StudyFlow.Application.Modules.Plans.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Application.Modules.Tasks;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Application.Tests.Tasks;

public sealed class StudyTasksUseCaseTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private static readonly DateTime Now = new(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);
    private readonly FakeTasks repository = new();

    [Fact]
    public async Task Ac01_Ac02_Ac03_AddEditAndToggleThroughTheRepository()
    {
        var useCase = CreateUseCase();
        var created = await useCase.CreateAsync(Input(repository.List.Id), Ct);
        var changes = Input(repository.List.Id) with { Title = "  Tiêu đề mới ", EstimateMin = 45, Priority = "High" };
        var updated = await useCase.UpdateAsync(created.Id, changes, Ct);

        Assert.Equal("Normal", created.Priority);
        Assert.Equal("Tiêu đề mới", updated.Title);
        Assert.Equal("High", updated.Priority);
        Assert.Equal((short)45, updated.EstimateMin);
        Assert.Equal(Now, (await useCase.ToggleAsync(created.Id, Ct)).CompletedAt);
        Assert.Null((await useCase.ToggleAsync(created.Id, Ct)).CompletedAt);
    }

    [Fact]
    public async Task Ac05_Ac07_Ac10_InvalidReferencesAndLimitFailWithoutWriting()
    {
        var useCase = CreateUseCase();
        var invalid = Input(Guid.NewGuid()) with { SubjectId = Guid.NewGuid(), PlanId = Guid.NewGuid() };
        var error = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.CreateAsync(invalid, Ct));
        Assert.Equal<string>(["listId", "planId", "subjectId"], error.Errors.Keys.Order(StringComparer.Ordinal).ToArray());
        Assert.Null(repository.Stored);

        repository.AtLimit = true;
        await Assert.ThrowsAsync<LimitExceededException>(() => useCase.CreateAsync(Input(repository.List.Id), Ct));
        Assert.Equal(1000, repository.RequestedLimit);
        Assert.Null(repository.Stored);
    }

    [Fact]
    public async Task Us13_CreateAndUpdate_AcceptKnownPlanId_AndPersistOnTask()
    {
        var planId = Guid.NewGuid();
        repository.KnownPlanId = planId;
        var useCase = CreateUseCase();

        var created = await useCase.CreateAsync(Input(repository.List.Id) with { PlanId = planId }, Ct);
        Assert.Equal(planId, created.PlanId);

        var cleared = await useCase.UpdateAsync(created.Id, Input(repository.List.Id) with { PlanId = null }, Ct);
        Assert.Null(cleared.PlanId);
    }

    private StudyTasks CreateUseCase() => new(repository, repository, repository, repository, new FixedClock(Now));
    private static StudyTaskInput Input(Guid listId) => new(listId, "Ôn Toán", null, null, null, null, null, null, null);

    private sealed record FixedClock(DateTime UtcNow) : IClock;

    private sealed class FakeTasks : IStudyTaskRepository, ITaskListRepository, ISubjectLookup, IPlanLookup
    {
        public TaskList List { get; } = new("Việc của tôi", "#2563EB");
        public StudyTask? Stored { get; private set; }
        public Guid? KnownPlanId { get; set; }
        public bool AtLimit { get; set; }
        public int RequestedLimit { get; private set; }

        public Task<bool> AddWithinLimitAsync(StudyTask task, int limit, CancellationToken ct)
        {
            RequestedLimit = limit;
            if (AtLimit) return Task.FromResult(false);
            Stored = task;
            return Task.FromResult(true);
        }

        public Task<StudyTask?> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(Stored?.Id == id ? Stored : null);
        Task<TaskList?> ITaskListRepository.FindAsync(Guid id, CancellationToken ct) => Task.FromResult(List.Id == id ? List : null);
        public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) => Task.FromResult(false);
        Task<bool> IPlanLookup.ExistsAsync(Guid planId, CancellationToken ct) => Task.FromResult(KnownPlanId == planId);
        public Task SaveAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<StudyTaskPage> ListAsync(Guid? id, bool includeCompleted, int page, int size, CancellationToken ct, Guid? planId = null) =>
            throw new NotSupportedException();
        public Task DeleteAsync(StudyTask task, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StudyTask>> DueBeforeAsync(DateTime end, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskListDto>> ReadAsync(Guid? id, CancellationToken ct) => throw new NotSupportedException();
        public Task<int?> LastSortOrderAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task AddAsync(TaskList list, bool isDefault, CancellationToken ct) => throw new NotSupportedException();
        public Task DeleteAsync(TaskList list, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
