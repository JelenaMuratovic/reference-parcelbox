using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParcelBox.Domain.Recovery.Models;

namespace ParcelBox.Infrastructure.Persistence.Configurations;

internal sealed class RecoveryRecordConfiguration : IEntityTypeConfiguration<RecoveryRecord>
{
    public void Configure(EntityTypeBuilder<RecoveryRecord> entity)
    {
        entity.ToTable("recovery_records");
        entity.HasKey(record => record.Id);
        entity.HasIndex(record => record.ParcelId);
        entity.Property(record => record.TrackingCode).HasMaxLength(64);
        entity.Property(record => record.LockerCode).HasMaxLength(32);
        entity.Property(record => record.CompartmentNumber).HasMaxLength(16);
        entity.Property(record => record.OperatorName).HasMaxLength(64);
        entity.Property(record => record.Note).HasMaxLength(256);
    }
}
