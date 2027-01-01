using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace DigitalWallet.Application.Features.Wallets;

public sealed record GetMyWalletsQuery : IRequest<IReadOnlyList<WalletResponse>>;

public sealed class GetMyWalletsQueryHandler : IRequestHandler<GetMyWalletsQuery, IReadOnlyList<WalletResponse>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUserService;

    public GetMyWalletsQueryHandler(
        IApplicationDbContext dbContext,
        ICurrentUserService currentUserService)
    {
        _dbContext = dbContext;
        _currentUserService = currentUserService;
    }

    public async Task<IReadOnlyList<WalletResponse>> Handle(GetMyWalletsQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId
            ?? throw new UnauthorizedException();

        var wallets = await _dbContext.Wallets
            .AsNoTracking()
            .Where(w => w.UserId == userId && !w.IsSystemWallet)
            .OrderBy(w => w.CreatedAt)
            .ToListAsync(cancellationToken);

        return wallets.Select(WalletResponse.From).ToList();
    }
}
