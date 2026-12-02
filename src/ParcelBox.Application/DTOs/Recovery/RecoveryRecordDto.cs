using ParcelBox.Domain.Recovery.Enums;

namespace ParcelBox.Application.DTOs.Recovery;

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

    public RecoveryRecordDto()
    {
    }

    public RecoveryRecordDto(Guid id, string? trackingCode, string lockerCode, string compartmentNumber, RecoveryDecision decision, string operatorName, string? note, DateTimeOffset recordedAt)
    {
        Id = id;
        TrackingCode = trackingCode;
        LockerCode = lockerCode;
        CompartmentNumber = compartmentNumber;
        Decision = decision;
        OperatorName = operatorName;
        Note = note;
        RecordedAt = recordedAt;
    }
}
