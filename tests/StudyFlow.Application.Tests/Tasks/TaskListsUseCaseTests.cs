using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Tasks;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Application.Tests.Tasks;

public sealed class TaskListsUseCaseTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly Owner owner = new();
    private readonly FakeRepository repository = new();

    [Fact]
    public async Task Ac01_OnlyCreatesTheDefaultWhenTheRepositoryIsEmpty()
    {
        var useCase = new TaskLists(repository, owner);
        var created = Assert.Single(await useCase.ListAsync(Ct));
        var reloaded = Assert.Single(await useCase.ListAsync(Ct));

        Assert.Equal("Việc của tôi", created.Name);
        Assert.Equal(TaskList.CreateDefault(owner.OwnerId).Id, created.Id);
        Assert.Equal(created, reloaded);
        Assert.Equal(1, repository.DefaultAdds);
    }

    [Fact]
    public async Task Ac02_Ac03_Ac05_CreateEditAndDeleteUseTheRepository()
    {
        var useCase = new TaskLists(repository, owner);
        var first = await useCase.CreateAsync(new("Việc", "#2563EB"), Ct);
        var second = await useCase.CreateAsync(new("Việc", "#2563EB"), Ct);
        var edited = await useCase.UpdateAsync(second.Id, new("  Bài   tập ", "#abcdef", null), Ct);
        await useCase.DeleteAsync(first.Id, Ct);

        Assert.Equal(0, first.SortOrder);
        Assert.Equal(1, second.SortOrder);
        Assert.Equal(second.SortOrder, edited.SortOrder);
        Assert.Equal("Bài tập", edited.Name);
        Assert.Equal("#ABCDEF", edited.ColorHex);
        Assert.Equal(edited, Assert.Single(await useCase.ListAsync(Ct)));
        Assert.Equal(0, repository.DefaultAdds);
    }

    private sealed class FakeRepository : ITaskListRepository
    {
        private readonly List<TaskList> lists = [];
        public int DefaultAdds { get; private set; }

        public Task<IReadOnlyList<TaskListDto>> ReadAsync(Guid? id, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<TaskListDto>>(lists.Where(list => id is null || list.Id == id)
                .Select(list => new TaskListDto(list.Id, list.Name, list.ColorHex, list.SortOrder, 0, 0)).ToArray());

        public Task<TaskList?> FindAsync(Guid id, CancellationToken ct) => Task.FromResult(lists.Find(list => list.Id == id));
        public Task<int?> LastSortOrderAsync(CancellationToken ct) => Task.FromResult(lists.Max(list => (int?)list.SortOrder));

        public Task AddAsync(TaskList list, bool isDefault, CancellationToken ct)
        {
            lists.Add(list);
            if (isDefault)
                DefaultAdds++;
            return Task.CompletedTask;
        }

        public Task SaveAsync(CancellationToken ct) => Task.CompletedTask;

        public Task DeleteAsync(TaskList list, CancellationToken ct)
        {
            lists.Remove(list);
            return Task.CompletedTask;
        }
    }

    private sealed class Owner : ICurrentOwner
    {
        public Guid OwnerId { get; } = Guid.NewGuid();
    }
}
