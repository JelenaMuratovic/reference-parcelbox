using ParcelBox.Web.Enums;

namespace ParcelBox.Web.ViewModels;

public sealed class PickupResolutionChoice
{
    public Guid ParcelId { get; }
    public PickupResolution Resolution { get; }

    public PickupResolutionChoice(Guid parcelId, PickupResolution resolution)
    {
        ParcelId = parcelId;
        Resolution = resolution;
    }
}
