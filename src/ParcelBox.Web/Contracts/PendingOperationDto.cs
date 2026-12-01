using ParcelBox.Web.Enums;

namespace ParcelBox.Web.Contracts;

public sealed class PendingOperationDto
{
    public Guid ParcelId { get; set; } = Guid.Empty;
    public string TrackingCode { get; set; } = string.Empty;
    public SizeCategory Size { get; set; }
    public PendingOperationType OperationType { get; set; }
    public Guid? CompartmentId { get; set; }
    public string? LockerCode { get; set; }
    public string? CompartmentNumber { get; set; }
}
