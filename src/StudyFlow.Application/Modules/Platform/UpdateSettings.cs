#pragma warning disable CS9113 // Khung kiem thu: bo khi hien thuc that.
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Platform;

public sealed class UpdateSettings(ICurrentOwner currentOwner, IOwnerRepository owners, IUnitOfWork unitOfWork)
{
    public Task<OwnerSettingsDto> HandleAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
