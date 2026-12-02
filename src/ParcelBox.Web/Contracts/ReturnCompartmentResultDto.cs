using ParcelBox.Web.Enums;

namespace ParcelBox.Web.Contracts;

public sealed class ReturnCompartmentResultDto
{
    public string LockerCode { get; set; } = string.Empty;
    public string CompartmentNumber { get; set; } = string.Empty;
    public CompartmentStatus CompartmentStatus { get; set; }
}
