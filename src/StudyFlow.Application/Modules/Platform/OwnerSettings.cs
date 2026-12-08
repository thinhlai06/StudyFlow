using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Platform;

/// <summary>Hien thuc cong khai IOwnerSettings, uy quyen cho use case.</summary>
public sealed class OwnerSettings(GetSettings get, UpdateSettings update) : IOwnerSettings
{
    public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken) => get.HandleAsync(cancellationToken);

    public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
        update.HandleAsync(request, cancellationToken);
}
