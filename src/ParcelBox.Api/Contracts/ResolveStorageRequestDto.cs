using ParcelBox.Application.Enums;

namespace ParcelBox.Api.Contracts;

public sealed class ResolveStorageRequestDto
{
    public StorageResolution Resolution { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string? Note { get; set; }

    public ResolveStorageRequestDto()
    {
    }

    public ResolveStorageRequestDto(StorageResolution resolution, string operatorName, string? note)
    {
        Resolution = resolution;
        OperatorName = operatorName;
        Note = note;
    }
}
