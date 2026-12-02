using ParcelBox.Domain.Lockers.Enums;

namespace ParcelBox.Application.DTOs.Recovery;

public sealed class ReturnCompartmentResultDto
{
    public string LockerCode { get; set; } = string.Empty;
    public string CompartmentNumber { get; set; } = string.Empty;
    public CompartmentStatus CompartmentStatus { get; set; }

    public ReturnCompartmentResultDto()
    {
    }

    public ReturnCompartmentResultDto(string lockerCode, string compartmentNumber, CompartmentStatus compartmentStatus)
    {
        LockerCode = lockerCode;
        CompartmentNumber = compartmentNumber;
        CompartmentStatus = compartmentStatus;
    }
}
