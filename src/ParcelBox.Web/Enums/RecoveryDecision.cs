namespace ParcelBox.Web.Enums;

public enum RecoveryDecision
{
    StorageConfirmed = 1,
    StorageReverted = 2,
    StorageRevertedCompartmentOutOfService = 3,
    PickupConfirmed = 4,
    PickupReverted = 5,
    CompartmentReturnedToService = 6
}
