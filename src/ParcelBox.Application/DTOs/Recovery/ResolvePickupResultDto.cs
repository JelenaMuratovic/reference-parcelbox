using ParcelBox.Domain.Lockers.Enums;
using ParcelBox.Domain.Parcels.Enums;

namespace ParcelBox.Application.DTOs.Recovery;

public sealed class ResolvePickupResultDto
{
    public string TrackingCode { get; set; } = string.Empty;
    public ParcelStatus ParcelStatus { get; set; }
    public CompartmentStatus CompartmentStatus { get; set; }

    public ResolvePickupResultDto()
    {
    }

    public ResolvePickupResultDto(string trackingCode, ParcelStatus parcelStatus, CompartmentStatus compartmentStatus)
    {
        TrackingCode = trackingCode;
        ParcelStatus = parcelStatus;
        CompartmentStatus = compartmentStatus;
    }
}
