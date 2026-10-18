using Ras.Application.Features.Identity.Commands.Login;
using Ras.Application.Features.Identity.Models;
using Ras.Application.Features.Identity.Ports;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;
using Xunit;

namespace Ras.UnitTests.Application.Features.Identity.Commands.Login;

public class LoginHandlerTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly User _user = User.Create(Guid.CreateVersion7(), "Jane", "Doe", SystemRole.Employee, _fixedTime);

    [Fact]
    public async Task Handle_InvalidCredentialsForDeactivatedUser_ReturnsInvalidCredentialsAndIssuesNoToken()
    {
        // A wrong password must not reveal that the account is deactivated.
        _user.Deactivate(_fixedTime);
        var credentials = new FakeCredentialsService(Result.Failure<Guid>(IdentityErrors.InvalidCredentials));

        var result = await Handle(credentials, "wrong");

        Assert.Equal(IdentityErrors.InvalidCredentials, result.Error);
        Assert.Null(credentials.TokensIssuedFor);
    }

    [Fact]
    public async Task Handle_ValidCredentialsForDeactivatedUser_FailsWithDeactivatedAndIssuesNoToken()
    {
        _user.Deactivate(_fixedTime);
        var credentials = new FakeCredentialsService(Result.Success(_user.Id));

        var result = await Handle(credentials, "Demo123!");

        Assert.Equal(UserErrors.Deactivated, result.Error);
        Assert.Null(credentials.TokensIssuedFor);
    }

    [Fact]
    public async Task Handle_ValidCredentialsForActiveUser_IssuesTokensAndReturnsUserId()
    {
        var credentials = new FakeCredentialsService(Result.Success(_user.Id));

        var result = await Handle(credentials, "Demo123!");

        Assert.Equal(_user.Id, result.Value);
        Assert.Equal(_user.Id, credentials.TokensIssuedFor);
    }

    private Task<Result<Guid>> Handle(FakeCredentialsService credentials, string password) =>
        new LoginHandler(credentials, new FakeUserRepository(_user)).Handle(new LoginCommand("jane@example.com", password), CancellationToken.None);

    private sealed class FakeCredentialsService(Result<Guid> validation) : ICredentialsService
    {
        public Guid? TokensIssuedFor { get; private set; }

        public Task<Result<Guid>> ValidateCredentialsAsync(string email, string password, CancellationToken ct) => Task.FromResult(validation);

        public Task<Result<Guid>> ValidateRefreshTokenAsync(string refreshToken, CancellationToken ct) => throw new NotSupportedException();

        public Task IssueTokensAsync(Guid userId, CancellationToken ct)
        {
            TokensIssuedFor = userId;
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
