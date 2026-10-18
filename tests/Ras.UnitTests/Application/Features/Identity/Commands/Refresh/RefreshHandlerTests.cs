using Ras.Application.Features.Identity.Commands.Refresh;
using Ras.Application.Features.Identity.Models;
using Ras.Application.Features.Identity.Ports;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;
using Xunit;

namespace Ras.UnitTests.Application.Features.Identity.Commands.Refresh;

public class RefreshHandlerTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly User _user = User.Create(Guid.CreateVersion7(), "Jane", "Doe", SystemRole.Employee, _fixedTime);

    [Fact]
    public async Task Handle_InvalidRefreshToken_ReturnsInvalidRefreshTokenAndIssuesNoToken()
    {
        var credentials = new FakeCredentialsService(Result.Failure<Guid>(IdentityErrors.InvalidRefreshToken));

        var result = await Handle(credentials);

        Assert.Equal(IdentityErrors.InvalidRefreshToken, result.Error);
        Assert.Equal(0, credentials.IssueCount);
    }

    [Fact]
    public async Task Handle_ValidTokenForDeactivatedUser_ReturnsInvalidRefreshTokenAndIssuesNoToken()
    {
        // A refresh token alone proves no password, so a deactivated user gets the same 401 as a bad token.
        _user.Deactivate(_fixedTime);
        var credentials = new FakeCredentialsService(Result.Success(_user.Id));

        var result = await Handle(credentials);

        Assert.Equal(IdentityErrors.InvalidRefreshToken, result.Error);
        Assert.Equal(0, credentials.IssueCount);
    }

    [Fact]
    public async Task Handle_ValidTokenForActiveUser_IssuesTokensOnceAndReturnsUserId()
    {
        var credentials = new FakeCredentialsService(Result.Success(_user.Id));

        var result = await Handle(credentials);

        Assert.Equal(_user.Id, result.Value);
        Assert.Equal(1, credentials.IssueCount);
    }

    private Task<Result<Guid>> Handle(FakeCredentialsService credentials) =>
        new RefreshHandler(credentials, new FakeUserRepository(_user)).Handle(new RefreshCommand("refresh-token"), CancellationToken.None);

    private sealed class FakeCredentialsService(Result<Guid> validation) : ICredentialsService
    {
        public int IssueCount { get; private set; }

        public Task<Result<Guid>> ValidateCredentialsAsync(string email, string password, CancellationToken ct) => throw new NotSupportedException();

        public Task<Result<Guid>> ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct) => Task.FromResult(validation);

        public Task IssueTokensAsync(Guid userId, CancellationToken ct)
        {
            IssueCount++;
            return Task.CompletedTask;
        }

        public Task<Result> CreateAsync(Guid userId, string email, string password, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeUserRepository(User user) : IUserRepository
    {
        public Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct) => Task.FromResult<User?>(user);

        public Task<IReadOnlyList<UserDetails>> GetAllAsync(Guid tenantId, CancellationToken ct) => throw new NotSupportedException();

        public Task<User?> GetByIdAsync(Guid tenantId, Guid id, CancellationToken ct) => throw new NotSupportedException();

        public void Add(User user) => throw new NotSupportedException();
    }
}
