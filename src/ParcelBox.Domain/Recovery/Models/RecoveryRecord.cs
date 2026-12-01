using ParcelBox.Domain.Recovery.Enums;

namespace ParcelBox.Domain.Recovery.Models;

public sealed class RecoveryRecord
{
    public Guid Id { get; set; }
    public Guid? ParcelId { get; set; }
    public string? TrackingCode { get; set; }
    public Guid CompartmentId { get; set; }
    public string LockerCode { get; set; } = string.Empty;
    public string CompartmentNumber { get; set; } = string.Empty;
    public RecoveryDecision Decision { get; set; }
    public string OperatorName { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}
