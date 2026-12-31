using DigitalWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DigitalWallet.Infrastructure.Persistence.Configurations;

internal sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("idempotency_records");

        builder.HasKey(r => r.Key).HasName("pk_idempotency_records");

        builder.Property(r => r.Key)
            .HasColumnName("key")
            .HasColumnType(ColumnTypes.Uuid)
            .ValueGeneratedNever();

        builder.Property(r => r.UserId)
            .HasColumnName("user_id")
            .HasColumnType(ColumnTypes.Uuid)
            .IsRequired();

        builder.Property(r => r.RequestHash)
            .HasColumnName("request_hash")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(r => r.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(ColumnTypes.EnumMaxLength)
            .IsRequired();

        builder.Property(r => r.ResponseStatusCode)
            .HasColumnName("response_status_code");

        // text: 204 gibi gövdesiz yanıtlarda boş string jsonb olarak geçersiz olurdu.
        builder.Property(r => r.ResponseBody)
            .HasColumnName("response_body")
            .HasColumnType(ColumnTypes.Text);

        builder.Property(r => r.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType(ColumnTypes.TimestampTz)
            .IsRequired();

        builder.Property(r => r.ExpiresAt)
            .HasColumnName("expires_at")
            .HasColumnType(ColumnTypes.TimestampTz)
            .IsRequired();

        builder.HasIndex(r => r.ExpiresAt)
            .HasDatabaseName("ix_idempotency_records_expires_at");

        builder.HasIndex(r => r.UserId)
            .HasDatabaseName("ix_idempotency_records_user_id");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .HasConstraintName("fk_idempotency_records_users_user_id")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
