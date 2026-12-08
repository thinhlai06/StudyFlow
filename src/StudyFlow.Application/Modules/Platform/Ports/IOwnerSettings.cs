namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Cong khai cho module khac doc mui gio, muc tieu phut va nguong streak cua khong gian hien tai; khong doc bang Owners truc tiep.</summary>
public interface IOwnerSettings
{
    Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken);

    /// <exception cref="ValidationFailedException">Gia tri ngoai khoang, hoac khong co truong nao de cap nhat.</exception>
    Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken);
}
