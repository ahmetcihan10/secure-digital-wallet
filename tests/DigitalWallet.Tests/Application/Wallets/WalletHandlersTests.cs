using System.Linq.Expressions;
using DigitalWallet.Application.Common.Interfaces;
using DigitalWallet.Application.Features.Wallets;
using DigitalWallet.Domain.Entities;
using DigitalWallet.Domain.Enums;
using DigitalWallet.Domain.Exceptions;
using DigitalWallet.Domain.ValueObjects;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using Moq;

namespace DigitalWallet.Tests.Application.Wallets;

public sealed class WalletHandlersTests
{
    private static (Mock<IApplicationDbContext> DbMock, List<Wallet> Store) CreateDbContextMock(
        params Wallet[] initialWallets)
    {
        var store = initialWallets.ToList();
        var queryable = store.AsQueryable();

        var dbSetMock = new Mock<DbSet<Wallet>>();
        dbSetMock.As<IAsyncEnumerable<Wallet>>()
            .Setup(d => d.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns(() => new TestAsyncEnumerator<Wallet>(store.GetEnumerator()));

        dbSetMock.As<IQueryable<Wallet>>()
            .Setup(m => m.Provider)
            .Returns(() => new TestAsyncQueryProvider<Wallet>(queryable.Provider));
        dbSetMock.As<IQueryable<Wallet>>()
            .Setup(m => m.Expression)
            .Returns(() => queryable.Expression);
        dbSetMock.As<IQueryable<Wallet>>()
            .Setup(m => m.ElementType)
            .Returns(() => queryable.ElementType);
        dbSetMock.As<IQueryable<Wallet>>()
            .Setup(m => m.GetEnumerator())
            .Returns(() => store.GetEnumerator());

        dbSetMock.Setup(d => d.Add(It.IsAny<Wallet>()))
            .Callback<Wallet>(w => store.Add(w));

        var dbMock = new Mock<IApplicationDbContext>();
        dbMock.Setup(d => d.Wallets).Returns(dbSetMock.Object);
        dbMock.Setup(d => d.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        return (dbMock, store);
    }

    private static Mock<ICurrentUserService> CreateCurrentUserMock(Guid userId, bool isAdmin = false)
    {
        var mock = new Mock<ICurrentUserService>();
        mock.Setup(u => u.UserId).Returns(userId);
        mock.Setup(u => u.IsAuthenticated).Returns(true);
        mock.Setup(u => u.IsAdmin).Returns(isAdmin);
        mock.Setup(u => u.Role).Returns(isAdmin ? "Admin" : "User");
        return mock;
    }

    [Fact]
    public async Task CreateWallet_WhenUserHasNoWalletInCurrency_ShouldCreateAndSaveWallet()
    {
        var userId = Guid.NewGuid();
        var (dbMock, store) = CreateDbContextMock();
        var currentUserMock = CreateCurrentUserMock(userId);
        var handler = new CreateWalletCommandHandler(dbMock.Object, currentUserMock.Object);

        var response = await handler.Handle(new CreateWalletCommand("try"), CancellationToken.None);

        response.UserId.Should().Be(userId);
        response.Currency.Should().Be("TRY");
        response.Balance.Should().Be(0m);
        response.Status.Should().Be(WalletStatus.Active.ToString());
        response.IsSystemWallet.Should().BeFalse();
        response.WalletNumber.Should().MatchRegex("^DW-TRY-[A-Z0-9]{12}$");
        store.Should().ContainSingle(w => w.Id == response.Id);
        dbMock.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateWallet_WhenSameCurrencyAlreadyExistsForUser_ShouldThrowConflictException()
    {
        var userId = Guid.NewGuid();
        var existing = Wallet.Create(userId, "DW-USD-1234567890AB", Currency.USD);
        var (dbMock, _) = CreateDbContextMock(existing);
        var currentUserMock = CreateCurrentUserMock(userId);
        var handler = new CreateWalletCommandHandler(dbMock.Object, currentUserMock.Object);

        var act = () => handler.Handle(new CreateWalletCommand("USD"), CancellationToken.None);

        await act.Should().ThrowAsync<ConflictException>();
        dbMock.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetWalletById_WhenRequestedByOwner_ShouldReturnWallet()
    {
        var ownerId = Guid.NewGuid();
        var wallet = Wallet.Create(ownerId, "DW-TRY-111122223333", Currency.TRY);
        var (dbMock, _) = CreateDbContextMock(wallet);
        var currentUserMock = CreateCurrentUserMock(ownerId);
        var handler = new GetWalletByIdQueryHandler(dbMock.Object, currentUserMock.Object);

        var response = await handler.Handle(new GetWalletByIdQuery(wallet.Id), CancellationToken.None);

        response.Id.Should().Be(wallet.Id);
        response.UserId.Should().Be(ownerId);
        response.WalletNumber.Should().Be("DW-TRY-111122223333");
    }

    [Fact]
    public async Task GetWalletById_WhenRequestedByAnotherNonAdminUser_ShouldThrowForbiddenException()
    {
        var ownerId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        var wallet = Wallet.Create(ownerId, "DW-TRY-444455556666", Currency.TRY);
        var (dbMock, _) = CreateDbContextMock(wallet);
        var currentUserMock = CreateCurrentUserMock(otherUserId, isAdmin: false);
        var handler = new GetWalletByIdQueryHandler(dbMock.Object, currentUserMock.Object);

        var act = () => handler.Handle(new GetWalletByIdQuery(wallet.Id), CancellationToken.None);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task GetWalletById_WhenRequestedByAdminForAnotherUsersWallet_ShouldReturnWallet()
    {
        var ownerId = Guid.NewGuid();
        var adminId = Guid.NewGuid();
        var wallet = Wallet.Create(ownerId, "DW-EUR-777788889999", Currency.EUR);
        var (dbMock, _) = CreateDbContextMock(wallet);
        var currentUserMock = CreateCurrentUserMock(adminId, isAdmin: true);
        var handler = new GetWalletByIdQueryHandler(dbMock.Object, currentUserMock.Object);

        var response = await handler.Handle(new GetWalletByIdQuery(wallet.Id), CancellationToken.None);

        response.Id.Should().Be(wallet.Id);
        response.UserId.Should().Be(ownerId);
    }

    [Fact]
    public async Task GetWalletById_WhenWalletDoesNotExist_ShouldThrowNotFoundException()
    {
        var (dbMock, _) = CreateDbContextMock();
        var currentUserMock = CreateCurrentUserMock(Guid.NewGuid());
        var handler = new GetWalletByIdQueryHandler(dbMock.Object, currentUserMock.Object);

        var act = () => handler.Handle(new GetWalletByIdQuery(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task FreezeAndActivateWallet_OnNormalWallet_ShouldTransitionStatusAndSave()
    {
        var wallet = Wallet.Create(Guid.NewGuid(), "DW-TRY-AAAABBBBCCCC", Currency.TRY);
        var (dbMock, _) = CreateDbContextMock(wallet);

        var freezeHandler = new FreezeWalletCommandHandler(dbMock.Object);
        var frozen = await freezeHandler.Handle(new FreezeWalletCommand(wallet.Id), CancellationToken.None);

        frozen.Status.Should().Be(WalletStatus.Frozen.ToString());

        var activateHandler = new ActivateWalletCommandHandler(dbMock.Object);
        var activated = await activateHandler.Handle(new ActivateWalletCommand(wallet.Id), CancellationToken.None);

        activated.Status.Should().Be(WalletStatus.Active.ToString());
        dbMock.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task FreezeWallet_OnSystemWallet_ShouldThrowDomainException()
    {
        var systemWallet = Wallet.CreateSystemWallet(Guid.NewGuid(), "SYS-SETTLEMENT-TRY", Currency.TRY);
        var (dbMock, _) = CreateDbContextMock(systemWallet);
        var handler = new FreezeWalletCommandHandler(dbMock.Object);

        var act = () => handler.Handle(new FreezeWalletCommand(systemWallet.Id), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        dbMock.Verify(d => d.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class TestAsyncQueryProvider<TEntity> : IAsyncQueryProvider
    {
        private readonly IQueryProvider _inner;

        public TestAsyncQueryProvider(IQueryProvider inner) => _inner = inner;

        public IQueryable CreateQuery(Expression expression)
            => new TestAsyncEnumerable<TEntity>(expression);

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
            => new TestAsyncEnumerable<TElement>(expression);

        public object? Execute(Expression expression) => _inner.Execute(expression);

        public TResult Execute<TResult>(Expression expression) => _inner.Execute<TResult>(expression);

        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var resultType = typeof(TResult).GetGenericArguments()[0];
            var executeMethod = typeof(IQueryProvider)
                .GetMethod(name: nameof(IQueryProvider.Execute), genericParameterCount: 1, types: [typeof(Expression)])!
                .MakeGenericMethod(resultType);

            var executionResult = executeMethod.Invoke(_inner, [expression]);

            return (TResult)typeof(Task)
                .GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(resultType)
                .Invoke(null, [executionResult])!;
        }
    }

    private sealed class TestAsyncEnumerable<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
    {
        public TestAsyncEnumerable(Expression expression) : base(expression)
        {
        }

        IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);

        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            => new TestAsyncEnumerator<T>(this.AsEnumerable().GetEnumerator());
    }

    private sealed class TestAsyncEnumerator<T> : IAsyncEnumerator<T>
    {
        private readonly IEnumerator<T> _inner;

        public TestAsyncEnumerator(IEnumerator<T> inner) => _inner = inner;

        public T Current => _inner.Current;

        public ValueTask<bool> MoveNextAsync() => new(_inner.MoveNext());

        public ValueTask DisposeAsync()
        {
            _inner.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
