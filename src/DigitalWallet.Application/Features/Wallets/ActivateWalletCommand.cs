using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Features.Wallets;

public sealed record ActivateWalletCommand(Guid WalletId) : IRequest<WalletResponse>;

public sealed class ActivateWalletCommandHandler : IRequestHandler<ActivateWalletCommand, WalletResponse>
{
    private readonly IApplicationDbContext _dbContext;

    public ActivateWalletCommandHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<WalletResponse> Handle(ActivateWalletCommand request, CancellationToken cancellationToken)
    {
        var wallet = await _dbContext.Wallets
            .FirstOrDefaultAsync(w => w.Id == request.WalletId, cancellationToken)
            ?? throw new NotFoundException("Wallet", request.WalletId);

        wallet.Activate();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return WalletResponse.From(wallet);
    }
}
