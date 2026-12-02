using ParcelBox.Web.Enums;

namespace ParcelBox.Web.Contracts;

public sealed class ResolvePickupResultDto
{
    public string TrackingCode { get; set; } = string.Empty;
    public ParcelStatus ParcelStatus { get; set; }
    public CompartmentStatus CompartmentStatus { get; set; }
}
