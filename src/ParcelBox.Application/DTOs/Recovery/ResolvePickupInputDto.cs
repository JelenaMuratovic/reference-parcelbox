using ParcelBox.Application.Enums;

namespace ParcelBox.Application.DTOs.Recovery;

public sealed class ResolvePickupInputDto
{
    public Guid ParcelId { get; set; } = Guid.Empty;
    public PickupResolution Resolution { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string? Note { get; set; }

    public ResolvePickupInputDto()
    {
    }

    public ResolvePickupInputDto(Guid parcelId, PickupResolution resolution, string operatorName, string? note)
    {
        ParcelId = parcelId;
        Resolution = resolution;
        OperatorName = operatorName;
        Note = note;
    }
}
