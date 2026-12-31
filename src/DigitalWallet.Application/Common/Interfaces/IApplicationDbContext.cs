using DigitalWallet.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }

    DbSet<Wallet> Wallets { get; }

    DbSet<Transaction> Transactions { get; }

    DbSet<LedgerEntry> LedgerEntries { get; }

    DbSet<IdempotencyRecord> IdempotencyRecords { get; }

    DbSet<OutboxMessage> OutboxMessages { get; }

    DbSet<FraudLog> FraudLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
