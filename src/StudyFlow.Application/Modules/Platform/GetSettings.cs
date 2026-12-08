#pragma warning disable CS9113 // Khung kiem thu: bo khi hien thuc that.
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Platform;

public sealed class GetSettings(ICurrentOwner currentOwner, IOwnerRepository owners)
{
    public Task<OwnerSettingsDto> HandleAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
