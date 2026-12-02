using ParcelBox.Application.Enums;
using ParcelBox.Domain.Lockers.Enums;
using ParcelBox.Domain.Parcels.Enums;

namespace ParcelBox.Application.DTOs.Recovery;

public sealed class ResolveStorageResultDto
{
    public string TrackingCode { get; set; } = string.Empty;
    public ParcelStatus ParcelStatus { get; set; }
    public CompartmentStatus? CompartmentStatus { get; set; }
    public PickupMessageStatus? MessageDelivery { get; set; }

    public ResolveStorageResultDto()
    {
    }

    public ResolveStorageResultDto(string trackingCode, ParcelStatus parcelStatus, CompartmentStatus? compartmentStatus, PickupMessageStatus? messageDelivery)
    {
        TrackingCode = trackingCode;
        ParcelStatus = parcelStatus;
        CompartmentStatus = compartmentStatus;
        MessageDelivery = messageDelivery;
    }
}
