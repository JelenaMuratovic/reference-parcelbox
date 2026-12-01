using ParcelBox.Application.Interfaces.Services;

namespace ParcelBox.Api.Endpoints;

public static class RecoveryEndpoints
{
    public static IEndpointRouteBuilder MapRecoveryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/recovery")
            .WithTags("Recovery");

        group.MapGet("/pending", GetPendingOperationsAsync);

        return endpoints;
    }

    private static async Task<IResult> GetPendingOperationsAsync(IRecoveryQueryService service, CancellationToken cancellationToken)
    {
        var operations = await service.GetPendingOperationsAsync(cancellationToken);
        return Results.Ok(operations);
    }
}
