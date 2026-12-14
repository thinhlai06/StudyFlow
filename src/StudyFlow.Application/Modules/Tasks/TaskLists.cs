using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Application.Modules.Tasks;

public sealed record TaskListInput(string? Name, string? ColorHex);
public sealed record TaskListUpdate(string? Name, string? ColorHex, int? SortOrder);
public sealed record TaskListDto(Guid Id, string Name, string ColorHex, int SortOrder, int Remaining, int Total);

public interface ITaskListRepository
{
    Task<IReadOnlyList<TaskListDto>> ReadAsync(Guid? id, CancellationToken ct);
    Task<TaskList?> FindAsync(Guid id, CancellationToken ct);
    Task<int?> LastSortOrderAsync(CancellationToken ct);
    Task AddAsync(TaskList list, bool isDefault, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task DeleteAsync(TaskList list, CancellationToken ct);
}

public sealed class TaskLists(ITaskListRepository repository, ICurrentOwner owner)
{
    public async Task<IReadOnlyList<TaskListDto>> ListAsync(CancellationToken ct)
    {
        var lists = await repository.ReadAsync(null, ct);
        if (lists.Count != 0)
            return lists;

        await repository.AddAsync(TaskList.CreateDefault(owner.OwnerId), isDefault: true, ct);
        return await repository.ReadAsync(null, ct);
    }

    public async Task<TaskListDto> CreateAsync(TaskListInput input, CancellationToken ct)
    {
        var (name, color) = Validate(input.Name, input.ColorHex);
        var last = await repository.LastSortOrderAsync(ct) ?? -1;
        if (last == int.MaxValue)
            throw new ValidationFailedException("sortOrder", "Đã hết thứ tự cho danh sách mới.");

        var list = new TaskList(name, color, last + 1);
        await repository.AddAsync(list, isDefault: false, ct);
        return new TaskListDto(list.Id, list.Name, list.ColorHex, list.SortOrder, 0, 0);
    }

    public async Task<TaskListDto> UpdateAsync(Guid id, TaskListUpdate input, CancellationToken ct)
    {
        var list = await FindAsync(id, ct);
        var (name, color) = Validate(input.Name, input.ColorHex);
        list.ChangeDetails(name, color, input.SortOrder);
        await repository.SaveAsync(ct);
        return (await repository.ReadAsync(id, ct)).SingleOrDefault() ?? throw Missing();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct) =>
        await repository.DeleteAsync(await FindAsync(id, ct), ct);

    private async Task<TaskList> FindAsync(Guid id, CancellationToken ct) =>
        await repository.FindAsync(id, ct) ?? throw Missing();

    private static NotFoundException Missing() => new("Không tìm thấy danh sách việc.");

    private static (string Name, string Color) Validate(string? name, string? color)
    {
        var errors = new Dictionary<string, string[]>();
        var normalizedName = TaskList.NormalizeName(name);
        var normalizedColor = TaskList.NormalizeColor(color);
        if (normalizedName is null)
            errors["name"] = ["Nhập tên hợp lệ từ 1 đến 100 ký tự."];
        if (normalizedColor is null)
            errors["colorHex"] = ["Màu phải có dạng #RRGGBB."];
        if (errors.Count != 0)
            throw new ValidationFailedException(errors);
        return (normalizedName!, normalizedColor!);
    }
}
