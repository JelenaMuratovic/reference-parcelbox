using Microsoft.AspNetCore.Components;
using ParcelBox.Web.Contracts;
using ParcelBox.Web.Enums;
using ParcelBox.Web.Interfaces;
using ParcelBox.Web.ViewModels;

namespace ParcelBox.Web.Components.Pages;

public partial class Home
{
    [Inject]
    private IParcelBoxApiClient Api { get; set; } = default!;

    [Inject]
    private ILockerControllerClient LockerController { get; set; } = default!;

    [Inject]
    private IMessageGatewayClient MessageGateway { get; set; } = default!;

    private readonly RegisterParcelForm _registerForm = new();
    private readonly PickupForm _pickupForm = new();
    private readonly RecoveryForm _recoveryForm = new();
    private List<CompartmentDetailsDto> OutOfServiceCompartments =>
        _compartments.Where(compartment => compartment.Status == CompartmentStatus.OutOfService).ToList();
    private readonly List<ActivityEntry> _activity = [];
    private ParcelDetailsDto? _currentParcel;
    private List<CompartmentDetailsDto> _compartments = [];
    private List<PendingOperationDto> _pendingOperations = [];
    private List<RecoveryRecordDto> _recoveryHistory = [];
    private List<SentMessageDto> _messages = [];
    private LockerMode? _lockerMode;
    private MessageGatewayMode? _messageMode;
    private bool _apiOnline;
    private bool _lockerOnline;
    private bool _messageOnline;
    private bool _busy;
    private CompartmentSelectionStrategy _storageStrategy = CompartmentSelectionStrategy.Compact;

    protected override async Task OnInitializedAsync()
    {
        await RefreshDashboardAsync();
    }
    private void SetStorageStrategy(CompartmentSelectionStrategy strategy)
    {
        _storageStrategy = strategy;
    }
    private Task RegisterAsync()
    {
        return ExecuteAsync(async () =>
        {
            var result = await Api.RegisterAsync(
                new RegisterParcelRequestDto(
                    _registerForm.TrackingCode,
                    _registerForm.RecipientPhone,
                    _registerForm.Size));

            if (result.IsFailure)
            {
                AddActivity($"Registration failed: {result.Error}");
                return;
            }

            _currentParcel = result.Value;
            _pickupForm.TrackingCode = result.Value.TrackingCode;
            AddActivity($"Parcel {result.Value.TrackingCode} registered as {result.Value.Size}.");
        });
    }

    private Task StoreAsync()
    {
        if (_currentParcel is null)
        {
            return Task.CompletedTask;
        }

        return ExecuteAsync(async () =>
        {
            var result = await Api.StoreAsync(_currentParcel.Id, _storageStrategy);

            if (result.IsFailure)
            {
                AddActivity($"Store failed: {result.Error}");
                await RefreshCurrentParcelAsync();
                await RefreshOperationalStateAsync();
                return;
            }

            AddActivity($"Parcel stored in {result.Value.LockerCode}/{result.Value.CompartmentNumber} " +
    $"using {result.Value.Strategy}: {result.Value.SelectionReason} " +
    $"Message: {result.Value.MessageDelivery}.");

            await RefreshCurrentParcelAsync();
            await RefreshOperationalStateAsync();
        });
    }

    private Task PickupAsync()
    {
        return ExecuteAsync(async () =>
        {
            var pickup = await Api.PickupAsync(_pickupForm.TrackingCode, _pickupForm.Code);

            if (pickup.IsFailure)
            {
                AddActivity($"Pickup failed: {pickup.Error}");
                await RefreshCurrentParcelAsync();
                await RefreshOperationalStateAsync();
                return;
            }

            AddActivity($"Parcel {_pickupForm.TrackingCode} picked up successfully.");
            await RefreshCurrentParcelAsync();
            await RefreshOperationalStateAsync();
        });
    }

    private Task ResolveStorageAsync(StorageResolutionChoice choice)
    {
        return ExecuteAsync(async () =>
        {
            var request = new ResolveStorageRequestDto(choice.Resolution, _recoveryForm.OperatorName, _recoveryForm.Note);
            var result = await Api.ResolveStorageAsync(choice.ParcelId, request);

            if (result.IsFailure)
            {
                AddActivity($"Storage resolution failed: {result.Error}");
                await RefreshOperationalStateAsync();
                return;
            }

            AddActivity(DescribeStorageResolution(result.Value));
            _recoveryForm.Note = string.Empty;

            await RefreshCurrentParcelAsync();
            await RefreshOperationalStateAsync();
        });
    }

    private Task ReissuePickupCodeAsync()
    {
        return ExecuteAsync(async () =>
        {
            var result = await Api.ReissuePickupCodeAsync(_pickupForm.TrackingCode);

            if (result.IsFailure)
            {
                AddActivity($"New pickup code failed: {result.Error}");
                await RefreshCurrentParcelAsync();
                await RefreshOperationalStateAsync();
                return;
            }

            _pickupForm.Code = string.Empty;
            AddActivity($"New pickup code issued for {result.Value.TrackingCode}; message {result.Value.MessageDelivery}.");
            await RefreshCurrentParcelAsync();
            await RefreshOperationalStateAsync();
        });
    }

    private string DescribeStorageResolution(ResolveStorageResultDto result)
    {
        var compartment = result.CompartmentStatus is null
            ? "no compartment"
            : $"compartment {result.CompartmentStatus}";
        var message = result.MessageDelivery is null
            ? string.Empty
            : $"; message {result.MessageDelivery}";

        return $"{_recoveryForm.OperatorName.Trim()} resolved {result.TrackingCode}: parcel {result.ParcelStatus}, {compartment}{message}.";
    }

    private Task ResolvePickupAsync(PickupResolutionChoice choice)
    {
        return ExecuteAsync(async () =>
        {
            var request = new ResolvePickupRequestDto(choice.Resolution, _recoveryForm.OperatorName, _recoveryForm.Note);
            var result = await Api.ResolvePickupAsync(choice.ParcelId, request);

            if (result.IsFailure)
            {
                AddActivity($"Pickup resolution failed: {result.Error}");
                await RefreshOperationalStateAsync();
                return;
            }

            AddActivity($"{_recoveryForm.OperatorName.Trim()} resolved pickup of {result.Value.TrackingCode}: parcel {result.Value.ParcelStatus}, compartment {result.Value.CompartmentStatus}.");
            _recoveryForm.Note = string.Empty;

            await RefreshCurrentParcelAsync();
            await RefreshOperationalStateAsync();
        });
    }

    private Task ReturnCompartmentToServiceAsync(CompartmentDetailsDto compartment)
    {
        return ExecuteAsync(async () =>
        {
            var request = new ReturnCompartmentRequestDto(_recoveryForm.OperatorName, _recoveryForm.Note);
            var result = await Api.ReturnCompartmentToServiceAsync(compartment.Id, request);

            if (result.IsFailure)
            {
                AddActivity($"Return to service failed: {result.Error}");
                await RefreshOperationalStateAsync();
                return;
            }

            AddActivity($"{_recoveryForm.OperatorName.Trim()} returned {result.Value.LockerCode}/{result.Value.CompartmentNumber} to service.");
            _recoveryForm.Note = string.Empty;

            await RefreshOperationalStateAsync();
        });
    }

    private Task RefreshDashboardAsync()
    {
        return ExecuteAsync(async () =>
        {
            await RefreshOperationalStateAsync();

            if (_currentParcel is not null)
            {
                await RefreshCurrentParcelAsync();
            }
        });
    }

    private async Task RefreshOperationalStateAsync()
    {
        var compartments = await Api.ListCompartmentsAsync();

        _compartments = compartments.IsSuccess ? compartments.Value : [];
        var pendingOperations = await Api.ListPendingOperationsAsync();
        _pendingOperations = pendingOperations.IsSuccess ? pendingOperations.Value : [];
        var recoveryHistory = await Api.ListRecoveryHistoryAsync();
        _recoveryHistory = recoveryHistory.IsSuccess ? recoveryHistory.Value : [];
        var lockerMode = await LockerController.GetModeAsync();
        _lockerMode = lockerMode.IsSuccess ? lockerMode.Value : null;
        var messageMode = await MessageGateway.GetModeAsync();
        _messageMode = messageMode.IsSuccess ? messageMode.Value : null;
        _messages = (await MessageGateway.ListMessagesAsync()).ToList();

        _apiOnline = await Api.IsHealthyAsync();
        _lockerOnline = await LockerController.IsHealthyAsync();
        _messageOnline = await MessageGateway.IsHealthyAsync();
    }

    private async Task RefreshCurrentParcelAsync()
    {
        if (_currentParcel is null)
        {
            return;
        }

        var result = await Api.GetAsync(_currentParcel.Id);

        if (result.IsSuccess)
        {
            _currentParcel = result.Value;
        }
    }

    private Task SetLockerModeAsync(LockerMode mode)
    {
        return ExecuteAsync(async () =>
        {
            var changed = await LockerController.SetModeAsync(mode);
            var lockerMode = await LockerController.GetModeAsync();
            _lockerMode = lockerMode.IsSuccess ? lockerMode.Value : null;
            _lockerOnline = await LockerController.IsHealthyAsync();

            AddActivity(changed
                ? $"Locker controller switched to {mode}."
                : "Locker controller mode change failed.");
        });
    }

    private Task SetMessageModeAsync(MessageGatewayMode mode)
    {
        return ExecuteAsync(async () =>
        {
            var changed = await MessageGateway.SetModeAsync(mode);
            var messageMode = await MessageGateway.GetModeAsync();
            _messageMode = messageMode.IsSuccess ? messageMode.Value : null;
            _messageOnline = await MessageGateway.IsHealthyAsync();

            AddActivity(changed
                ? $"Message gateway switched to {mode}."
                : "Message gateway mode change failed.");
        });
    }

    private Task ClearMessagesAsync()
    {
        return ExecuteAsync(async () =>
        {
            var cleared = await MessageGateway.ClearMessagesAsync();
            _messages = (await MessageGateway.ListMessagesAsync()).ToList();

            AddActivity(cleared
                ? "Message gateway inbox cleared."
                : "Message gateway inbox could not be cleared.");
        });
    }

    private async Task ExecuteAsync(Func<Task> action)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;

        try
        {
            await action();
        }
        finally
        {
            _busy = false;
        }
    }

    private void AddActivity(string message)
    {
        _activity.Insert(0, new ActivityEntry(DateTimeOffset.Now, message));

        if (_activity.Count > 12)
        {
            _activity.RemoveAt(_activity.Count - 1);
        }
    }

    private void ClearActivity()
    {
        _activity.Clear();
    }

    private void UsePickupCode(string pickupCode)
    {
        _pickupForm.Code = pickupCode;
        AddActivity("Pickup code selected from the message gateway inbox.");
    }
}
