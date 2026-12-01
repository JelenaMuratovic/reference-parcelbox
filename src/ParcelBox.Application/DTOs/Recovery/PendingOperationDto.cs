using ParcelBox.Application.Enums;
using ParcelBox.Domain.Common.Enums;

namespace ParcelBox.Application.DTOs.Recovery;

public sealed class PendingOperationDto
{
    public Guid ParcelId { get; set; } = Guid.Empty;
    public string TrackingCode { get; set; } = string.Empty;
    public SizeCategory Size { get; set; }
    public PendingOperationType OperationType { get; set; }
    public Guid? CompartmentId { get; set; }
    public string? LockerCode { get; set; }
    public string? CompartmentNumber { get; set; }

    public PendingOperationDto()
    {
    }

    public PendingOperationDto(Guid parcelId, string trackingCode, SizeCategory size, PendingOperationType operationType, Guid? compartmentId, string? lockerCode, string? compartmentNumber)
    {
        ParcelId = parcelId;
        TrackingCode = trackingCode;
        Size = size;
        OperationType = operationType;
        CompartmentId = compartmentId;
        LockerCode = lockerCode;
        CompartmentNumber = compartmentNumber;
    }
}
