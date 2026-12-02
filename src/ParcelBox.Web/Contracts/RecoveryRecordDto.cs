using ParcelBox.Web.Enums;

namespace ParcelBox.Web.Contracts;

public sealed class RecoveryRecordDto
{
    public Guid Id { get; set; } = Guid.Empty;
    public string? TrackingCode { get; set; }
    public string LockerCode { get; set; } = string.Empty;
    public string CompartmentNumber { get; set; } = string.Empty;
    public RecoveryDecision Decision { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}
