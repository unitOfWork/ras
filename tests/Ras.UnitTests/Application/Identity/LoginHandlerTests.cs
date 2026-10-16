using Ras.Application.Features.Identity.Commands.Login;
using Ras.Application.Features.Identity.Models;
using Ras.Application.Features.Identity.Ports;
using Ras.Domain.Common;
using Ras.Domain.Users.Models;
using Ras.Domain.Users.Repositories;
using Xunit;

namespace Ras.UnitTests.Application.Identity;

public class LoginHandlerTests
{
    private static readonly DateTimeOffset _fixedTime = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);

    private readonly FakeUserRepository _users = new();

    [Fact]
    public async Task Handle_InvalidCredentialsForDeactivatedUser_ReturnsInvalidCredentialsAndIssuesNoToken()
    {
        // A wrong password must not reveal that the account is deactivated.
        var user = AddUser();
        user.Deactivate(_fixedTime);
        var credentialsService = new FakeCredentialsService(Result.Failure<Guid>(IdentityErrors.InvalidCredentials));

        var result = await CreateHandler(credentialsService).Handle(new LoginCommand("jane@example.com", "wrong"), CancellationToken.None);

        Assert.Equal(IdentityErrors.InvalidCredentials, result.Error);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
        Assert.Null(credentialsService.TokensIssuedFor);
    }

    [Fact]
    public async Task Handle_ValidCredentialsForDeactivatedUser_FailsWithDeactivatedAndIssuesNoToken()
    {
        var user = AddUser();
        user.Deactivate(_fixedTime);
        var credentialsService = new FakeCredentialsService(Result.Success(user.Id));

        var result = await CreateHandler(credentialsService).Handle(new LoginCommand("jane@example.com", "Demo123!"), CancellationToken.None);

        Assert.Equal(UserErrors.Deactivated, result.Error);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
        Assert.Null(credentialsService.TokensIssuedFor);
    }

    [Fact]
    public async Task Handle_ValidCredentialsForActiveUser_IssuesTokensAndReturnsUserId()
    {
        var user = AddUser();
        var credentialsService = new FakeCredentialsService(Result.Success(user.Id));

        var result = await CreateHandler(credentialsService).Handle(new LoginCommand("jane@example.com", "Demo123!"), CancellationToken.None);

        Assert.Equal(user.Id, result.Value);
        Assert.Equal(user.Id, credentialsService.TokensIssuedFor);
    }

    private User AddUser()
    {
        var user = User.Create(Guid.CreateVersion7(), "Jane", "Doe", SystemRole.Employee, _fixedTime);
        _users.Add(user);
        return user;
    }

    private LoginHandler CreateHandler(FakeCredentialsService credentialsService) => new(credentialsService, _users);

    private sealed class FakeCredentialsService(Result<Guid> credentialsResult) : ICredentialsService
    {
        public Guid? TokensIssuedFor { get; private set; }

        public Task<Result<Guid>> ValidateCredentialsAsync(string email, string password, CancellationToken ct) =>
            Task.FromResult(credentialsResult);

        public Task IssueTokensAsync(Guid userId, CancellationToken ct)
        {
            TokensIssuedFor = userId;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        private readonly Dictionary<Guid, User> _users = [];

        public void Add(User user) => _users[user.Id] = user;

        public Task<User?> GetByCredentialsIdAsync(Guid credentialsId, CancellationToken ct) =>
            Task.FromResult(_users.GetValueOrDefault(credentialsId));
    }
}
