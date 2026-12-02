using ParcelBox.Application.Services;
using ParcelBox.Application.Tests.TestDoubles;
using ParcelBox.Domain.Common.Enums;
using ParcelBox.Domain.Lockers.Enums;
using ParcelBox.Domain.Lockers.Models;

namespace ParcelBox.Application.Tests.Services;

public sealed class CompartmentServiceTests
{
    [Fact]
    public async Task GetAllAsync_ReturnsCompartmentDetails()
    {
        var repository = new CompartmentRepositoryFake();
        repository.Items.Add(new Compartment
        {
            Id = Guid.NewGuid(),
            LockerCode = "PB-01",
            Number = "A1",
            Size = SizeCategory.Small,
            Status = CompartmentStatus.Available
        });

        var service = new CompartmentService(repository);

        var result = await service.GetAllAsync(CancellationToken.None);

        var compartment = Assert.Single(result);
        Assert.Equal("PB-01", compartment.LockerCode);
        Assert.Equal("A1", compartment.Number);
        Assert.Equal(CompartmentStatus.Available, compartment.Status);
    }

    [Fact]
    public async Task GetAllAsync_IncludesOutOfServiceDetails()
    {
        var since = DateTimeOffset.Parse("2026-01-01T08:00:00+00:00");
        var repository = new CompartmentRepositoryFake();
        repository.Items.Add(new Compartment
        {
            Id = Guid.NewGuid(),
            LockerCode = "PB-01",
            Number = "B1",
            Size = SizeCategory.Medium,
            Status = CompartmentStatus.OutOfService,
            OutOfServiceReason = "Lock does not close",
            OutOfServiceSince = since
        });

        var service = new CompartmentService(repository);

        var result = await service.GetAllAsync(CancellationToken.None);

        var compartment = Assert.Single(result);
        Assert.Equal(CompartmentStatus.OutOfService, compartment.Status);
        Assert.Equal("Lock does not close", compartment.OutOfServiceReason);
        Assert.Equal(since, compartment.OutOfServiceSince);
    }
}
