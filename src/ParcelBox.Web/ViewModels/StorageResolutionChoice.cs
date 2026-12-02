using ParcelBox.Web.Enums;

namespace ParcelBox.Web.ViewModels;

public sealed class StorageResolutionChoice
{
    public Guid ParcelId { get; }
    public StorageResolution Resolution { get; }

    public StorageResolutionChoice(Guid parcelId, StorageResolution resolution)
    {
        ParcelId = parcelId;
        Resolution = resolution;
    }
}
