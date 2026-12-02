using ParcelBox.Api.Contracts;
using ParcelBox.Api.Extensions;
using ParcelBox.Application.DTOs.Recovery;
using ParcelBox.Application.Interfaces.Services;

namespace ParcelBox.Api.Endpoints;

public static class RecoveryEndpoints
{
    public static IEndpointRouteBuilder MapRecoveryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/recovery")
            .WithTags("Recovery");

        group.MapGet("/pending", GetPendingOperationsAsync);
        group.MapPost("/storage/{parcelId:guid}", ResolveStorageAsync);
        group.MapPost("/pickup/{parcelId:guid}", ResolvePickupAsync);
        group.MapPost("/compartments/{compartmentId:guid}/return-to-service", ReturnCompartmentToServiceAsync);
        group.MapGet("/history", GetHistoryAsync);

        return endpoints;
    }

    private static async Task<IResult> GetPendingOperationsAsync(IRecoveryQueryService service, CancellationToken cancellationToken)
    {
        var operations = await service.GetPendingOperationsAsync(cancellationToken);
        return Results.Ok(operations);
    }

    private static async Task<IResult> GetHistoryAsync(IRecoveryQueryService service, CancellationToken cancellationToken)
    {
        var history = await service.GetHistoryAsync(cancellationToken);
        return Results.Ok(history);
    }

    private static async Task<IResult> ResolveStorageAsync(Guid parcelId, ResolveStorageRequestDto request, IRecoveryService service, CancellationToken cancellationToken)
    {
        var input = new ResolveStorageInputDto(
            parcelId,
            request.Resolution,
            request.OperatorName,
            request.Note);

        var result = await service.ResolveStorageAsync(input, cancellationToken);

        return result.IsFailure
            ? result.Error.ToProblemResult()
            : Results.Ok(result.Value);
    }

    private static async Task<IResult> ResolvePickupAsync(Guid parcelId, ResolvePickupRequestDto request, IRecoveryService service, CancellationToken cancellationToken)
    {
        var input = new ResolvePickupInputDto(
            parcelId,
            request.Resolution,
            request.OperatorName,
            request.Note);

        var result = await service.ResolvePickupAsync(input, cancellationToken);

        return result.IsFailure
            ? result.Error.ToProblemResult()
            : Results.Ok(result.Value);
    }

    private static async Task<IResult> ReturnCompartmentToServiceAsync(Guid compartmentId, ReturnCompartmentRequestDto request, IRecoveryService service, CancellationToken cancellationToken)
    {
        var input = new ReturnCompartmentInputDto(
            compartmentId,
            request.OperatorName,
            request.Note);

        var result = await service.ReturnCompartmentToServiceAsync(input, cancellationToken);

        return result.IsFailure
            ? result.Error.ToProblemResult()
            : Results.Ok(result.Value);
    }
}
