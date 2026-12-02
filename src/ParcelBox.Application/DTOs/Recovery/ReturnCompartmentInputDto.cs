namespace ParcelBox.Application.DTOs.Recovery;

public sealed class ReturnCompartmentInputDto
{
    public Guid CompartmentId { get; set; } = Guid.Empty;
    public string OperatorName { get; set; } = string.Empty;
    public string? Note { get; set; }

    public ReturnCompartmentInputDto()
    {
    }

    public ReturnCompartmentInputDto(Guid compartmentId, string operatorName, string? note)
    {
        CompartmentId = compartmentId;
        OperatorName = operatorName;
        Note = note;
    }
}
