using ParcelBox.Application.Enums;

namespace ParcelBox.Api.Contracts;

public sealed class ResolvePickupRequestDto
{
    public PickupResolution Resolution { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string? Note { get; set; }

    public ResolvePickupRequestDto()
    {
    }

    public ResolvePickupRequestDto(PickupResolution resolution, string operatorName, string? note)
    {
        Resolution = resolution;
        OperatorName = operatorName;
        Note = note;
    }
}
