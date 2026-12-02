using ParcelBox.Application.Enums;

namespace ParcelBox.Application.DTOs.Recovery;

public sealed class ResolveStorageInputDto
{
    public Guid ParcelId { get; set; } = Guid.Empty;
    public StorageResolution Resolution { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string? Note { get; set; }

    public ResolveStorageInputDto()
    {
    }

    public ResolveStorageInputDto(Guid parcelId, StorageResolution resolution, string operatorName, string? note)
    {
        ParcelId = parcelId;
        Resolution = resolution;
        OperatorName = operatorName;
        Note = note;
    }
}
