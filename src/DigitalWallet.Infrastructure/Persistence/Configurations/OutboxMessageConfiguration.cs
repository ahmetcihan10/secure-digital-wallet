using DigitalWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalWallet.Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");

        builder.HasKey(m => m.Id).HasName("pk_outbox_messages");

        builder.Property(m => m.Id)
            .HasColumnName("id")
            .HasColumnType(ColumnTypes.Uuid)
            .ValueGeneratedNever();

        builder.Property(m => m.Type)
            .HasColumnName("type")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(m => m.Payload)
            .HasColumnName("payload")
            .HasColumnType(ColumnTypes.Jsonb)
            .IsRequired();

        builder.Property(m => m.CorrelationId)
            .HasColumnName("correlation_id")
            .HasMaxLength(ColumnTypes.CorrelationIdMaxLength)
            .IsRequired();

        builder.Property(m => m.OccurredOn)
            .HasColumnName("occurred_on")
            .HasColumnType(ColumnTypes.TimestampTz)
            .IsRequired();

        builder.Property(m => m.ProcessedOn)
            .HasColumnName("processed_on")
            .HasColumnType(ColumnTypes.TimestampTz);

        builder.Property(m => m.RetryCount)
            .HasColumnName("retry_count")
            .IsRequired();

        builder.Property(m => m.NextRetryAt)
            .HasColumnName("next_retry_at")
            .HasColumnType(ColumnTypes.TimestampTz);

        builder.Property(m => m.Error)
            .HasColumnName("error")
            .HasColumnType(ColumnTypes.Text);

        // Yalnızca işlenmemiş mesajları içeren partial index (outbox poller için).
        builder.HasIndex(m => m.ProcessedOn)
            .HasFilter("processed_on IS NULL")
            .HasDatabaseName("ix_outbox_messages_unprocessed");
    }
}
