using ParcelBox.Application.Enums;

namespace ParcelBox.Api.Extensions;

internal static class RecoveryErrorHttpExtensions
{
    public static IResult ToProblemResult(this RecoveryOperationError error)
    {
        return error switch
        {
            RecoveryOperationError.ParcelNotFound => ProblemResults.Create(error, 404, "Parcel was not found."),
            RecoveryOperationError.OperationNotPending => ProblemResults.Create(error, 409, "Parcel is not waiting for operator review."),
            RecoveryOperationError.InvalidResolution => ProblemResults.Create(error, 400, "Resolution is invalid."),
            RecoveryOperationError.OperatorNameRequired => ProblemResults.Create(error, 400, "Operator name is required."),
            RecoveryOperationError.OperatorNameTooLong => ProblemResults.Create(error, 400, "Operator name can have at most 64 characters."),
            RecoveryOperationError.NoteTooLong => ProblemResults.Create(error, 400, "Note can have at most 256 characters."),
            RecoveryOperationError.OutOfServiceReasonRequired => ProblemResults.Create(error, 400, "A reason is required to take a compartment out of service."),
            RecoveryOperationError.CompartmentNotLinked => ProblemResults.Create(error, 409, "No compartment is linked to this parcel; it can only be returned to the courier."),
            RecoveryOperationError.CompartmentNotReserved => ProblemResults.Create(error, 409, "Compartment is not reserved for this parcel."),
            RecoveryOperationError.CompartmentNotOccupied => ProblemResults.Create(error, 409, "Compartment is not occupied by this parcel."),
            RecoveryOperationError.CompartmentNotFound => ProblemResults.Create(error, 404, "Compartment was not found."),
            RecoveryOperationError.CompartmentNotOutOfService => ProblemResults.Create(error, 409, "Compartment is not out of service."),
            RecoveryOperationError.AlreadyResolved => ProblemResults.Create(error, 409, "Another operator already resolved this operation."),
            RecoveryOperationError.PickupAccessInvalid => ProblemResults.Create(error, 500, "Pickup access could not be prepared."),
            RecoveryOperationError.PersistenceUnavailable => ProblemResults.Create(error, 503, "Database operation failed. Try again later."),
            _ => ProblemResults.Create(error, 500, "The operation could not be completed.")
        };
    }
}
