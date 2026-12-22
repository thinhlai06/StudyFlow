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
    public async Task GetTodayTasks_IncludesTaskIdOverdueFlagAndCounts_AndCapsDisplayAtFive()
    {
        var candidates = new List<StudyTask>();
        for (var i = 0; i < 6; i++)
        {
            var t = new StudyTask(repository.List.Id, $"Việc {i + 1}");
            var due = i < 2 ? Now.AddHours(-(2 - i)) : Now.AddHours(i);
            t.Edit(repository.List.Id, $"Việc {i + 1}", null, due, TaskPriority.Normal, null, null, 0);
            candidates.Add(t);
        }
        repository.DueCandidates = candidates;

        var query = new GetTodayTasks(repository, new FakeSettings("Asia/Ho_Chi_Minh"), new FixedClock(Now));
        var result = await query.HandleAsync(Ct);

        Assert.Equal(6, result.Total);
        Assert.Equal(2, result.Overdue);
        Assert.Equal(5, result.Items.Count);
        Assert.Equal(candidates[0].Id, result.Items[0].Id);
        Assert.Equal("Việc 1", result.Items[0].Title);
        Assert.True(result.Items[0].Overdue);
        Assert.Equal(candidates[2].Id, result.Items[2].Id);
        Assert.False(result.Items[2].Overdue);
        Assert.DoesNotContain(result.Items, item => item.Id == candidates[5].Id);
    }

    [Fact]
    public async Task ListOpenAsync_ValidatesLimitRange_AndForwardsSubjectFilter()
    {
        var useCase = CreateUseCase();
        var subjectId = Guid.NewGuid();
        repository.OpenOptions = [new OpenTaskOptionDto(Guid.NewGuid(), "Làm đề 1", subjectId, Now.AddHours(2), "High")];

        var invalidLow = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.ListOpenAsync(null, 0, Ct));
        Assert.Contains("limit", invalidLow.Errors.Keys);
        var invalidHigh = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.ListOpenAsync(null, 201, Ct));
        Assert.Contains("limit", invalidHigh.Errors.Keys);

        var items = await useCase.ListOpenAsync(subjectId, 50, Ct);
        var item = Assert.Single(items);
        Assert.Equal("Làm đề 1", item.Title);
        Assert.Equal(subjectId, repository.LastOpenSubjectId);
        Assert.Equal(50, repository.LastOpenLimit);
    }

    private StudyTasks CreateUseCase() => new(repository, repository, repository, new FixedClock(Now));
    private static StudyTaskInput Input(Guid listId) => new(listId, "Ôn Toán", null, null, null, null, null, null, null);

    private sealed record FixedClock(DateTime UtcNow) : IClock;

    private sealed class FakeSettings(string timeZone) : IOwnerSettings
    {
        public Task<OwnerSettingsDto> GetAsync(CancellationToken ct) =>
            Task.FromResult(new OwnerSettingsDto("Minh", timeZone, 60, 10));

        public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken ct) =>
            throw new NotSupportedException();
    }

    private sealed class FakeTasks : IStudyTaskRepository, ITaskListRepository, ISubjectLookup
    {
        public TaskList List { get; } = new("Việc của tôi", "#2563EB");
        public StudyTask? Stored { get; private set; }
        public IReadOnlyList<StudyTask> DueCandidates { get; set; } = [];
        public IReadOnlyList<OpenTaskOptionDto> OpenOptions { get; set; } = [];
        public Guid? LastOpenSubjectId { get; private set; }
        public int LastOpenLimit { get; private set; }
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
        public Task SaveAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<StudyTaskPage> ListAsync(Guid? id, bool includeCompleted, int page, int size, CancellationToken ct) =>
            throw new NotSupportedException();
        public Task<IReadOnlyList<OpenTaskOptionDto>> ListOpenAsync(Guid? subjectId, int limit, CancellationToken ct)
        {
            LastOpenSubjectId = subjectId;
            LastOpenLimit = limit;
            return Task.FromResult(OpenOptions);
        }
        public Task DeleteAsync(StudyTask task, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<StudyTask>> DueBeforeAsync(DateTime end, CancellationToken ct) => Task.FromResult(DueCandidates);
        public Task<IReadOnlyList<TaskListDto>> ReadAsync(Guid? id, CancellationToken ct) => throw new NotSupportedException();
        public Task<int?> LastSortOrderAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task AddAsync(TaskList list, bool isDefault, CancellationToken ct) => throw new NotSupportedException();
        public Task DeleteAsync(TaskList list, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
