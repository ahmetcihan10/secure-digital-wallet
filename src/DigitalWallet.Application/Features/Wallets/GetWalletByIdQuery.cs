using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Features.Wallets;

public sealed record GetWalletByIdQuery(Guid WalletId) : IRequest<WalletResponse>;

public sealed class GetWalletByIdQueryHandler : IRequestHandler<GetWalletByIdQuery, WalletResponse>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public GetWalletByIdQueryHandler(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<WalletResponse> Handle(GetWalletByIdQuery request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId;
        if (currentUserId is null && !_currentUserService.IsAdmin)
        {
            throw new UnauthorizedException();
        }

        var wallet = await _dbContext.Wallets
            .AsNoTracking()
            .FirstOrDefaultAsync(w => w.Id == request.WalletId, cancellationToken)
            ?? throw new NotFoundException("Wallet", request.WalletId);

        if (wallet.UserId != currentUserId && !_currentUserService.IsAdmin)
        {
            throw new ForbiddenException("Bu cüzdana erişim yetkiniz bulunmamaktadır.");
        }

        return WalletResponse.From(wallet);
    }
}
