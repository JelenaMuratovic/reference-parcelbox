namespace ParcelBox.Application.Enums;

public enum RecoveryOperationError
{
    None = 0,
    ParcelNotFound = 1,
    OperationNotPending = 2,
    InvalidResolution = 3,
    OperatorNameRequired = 4,
    OperatorNameTooLong = 5,
    NoteTooLong = 6,
    OutOfServiceReasonRequired = 7,
    CompartmentNotLinked = 8,
    CompartmentNotReserved = 9,
    AlreadyResolved = 10,
    PickupAccessInvalid = 11,
    PersistenceUnavailable = 12,
    CompartmentNotOccupied = 13,
    CompartmentNotFound = 14,
    CompartmentNotOutOfService = 15
}
