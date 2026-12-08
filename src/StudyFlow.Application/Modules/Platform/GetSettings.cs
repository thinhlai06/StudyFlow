using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Platform;

public sealed class GetSettings(ICurrentOwner currentOwner, IOwnerRepository owners)
{
    public async Task<OwnerSettingsDto> HandleAsync(CancellationToken cancellationToken)
    {
        var owner = await owners.FindAsync(currentOwner.OwnerId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy không gian của bạn.");
        return OwnerSettingsDto.From(owner);
    }
}
