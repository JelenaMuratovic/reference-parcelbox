namespace ParcelBox.Web.Contracts;

public sealed class ReturnCompartmentRequestDto
{
    public string OperatorName { get; set; } = string.Empty;
    public string? Note { get; set; }

    public ReturnCompartmentRequestDto()
    {
    }

    public ReturnCompartmentRequestDto(string operatorName, string? note)
    {
        OperatorName = operatorName;
        Note = note;
    }
}
