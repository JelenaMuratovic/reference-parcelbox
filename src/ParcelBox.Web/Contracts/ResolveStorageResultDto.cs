using ParcelBox.Web.Enums;

namespace ParcelBox.Web.Contracts;

public sealed class ResolveStorageResultDto
{
    public string TrackingCode { get; set; } = string.Empty;
    public ParcelStatus ParcelStatus { get; set; }
    public CompartmentStatus? CompartmentStatus { get; set; }
    public PickupMessageStatus? MessageDelivery { get; set; }
}
