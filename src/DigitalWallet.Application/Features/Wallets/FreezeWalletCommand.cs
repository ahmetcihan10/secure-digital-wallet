using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Features.Wallets;

public sealed record FreezeWalletCommand(Guid WalletId) : IRequest<WalletResponse>;

public sealed class FreezeWalletCommandHandler : IRequestHandler<FreezeWalletCommand, WalletResponse>
{
    private readonly IApplicationDbContext _dbContext;

    public FreezeWalletCommandHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WalletResponse> Handle(FreezeWalletCommand request, CancellationToken cancellationToken)
    {
        var wallet = await _dbContext.Wallets
            .FirstOrDefaultAsync(w => w.Id == request.WalletId, cancellationToken)
            ?? throw new NotFoundException("Wallet", request.WalletId);

        wallet.Freeze();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return WalletResponse.From(wallet);
    }
}
