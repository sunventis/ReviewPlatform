using ReviewPlatform.Application.Abstractions.Links;
using ReviewPlatform.Application.Abstractions.Security;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Features.QrCodes.Create;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.UnitTests.QrCodes;

public sealed class CreateQrCodeCommandHandlerTests
{
    [Fact]
    public async Task Handle_CreatesQrAndRevokesPreviousCode()
    {
        var tenantId = Guid.NewGuid();
        var touchpointId = Guid.NewGuid();
        var locationId = Guid.NewGuid();
        var repository = new FakeRepository(new QrTouchpoint(touchpointId, locationId));
        var handler = new CreateQrCodeCommandHandler(repository, new TenantContext(tenantId),
            new FixedClock(), new FakeTokens(), new FakeLinks());

        var result = await handler.Handle(new CreateQrCodeCommand(touchpointId, null), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(touchpointId, result.Value!.TouchpointId);
        Assert.Equal("http://app.test/survey/raw-token-value", result.Value.SurveyUrl);
        Assert.True(repository.Revoked);
        Assert.NotNull(repository.Added);
        Assert.Equal(tenantId, repository.Added!.TenantId);
    }

    private sealed class FakeRepository(QrTouchpoint touchpoint) : ICreateQrCodeRepository
    {
        public bool Revoked { get; private set; }
        public SurveyQrCode? Added { get; private set; }
        public Task<QrTouchpoint?> FindActiveTouchpointAsync(Guid touchpointId, CancellationToken cancellationToken) =>
            Task.FromResult<QrTouchpoint?>(touchpoint);
        public Task<bool> CanCurrentUserAccessLocationAsync(Guid locationId, CancellationToken cancellationToken) =>
            Task.FromResult(true);
        public Task RevokeActiveAsync(Guid touchpointId, DateTimeOffset now, CancellationToken cancellationToken)
        { Revoked = true; return Task.CompletedTask; }
        public void Add(SurveyQrCode qrCode) => Added = qrCode;
    }

    private sealed class TenantContext(Guid id) : ICurrentTenant
    {
        public Guid? Id { get; } = id;
        public bool IsAvailable => true;
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 8, 22, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class FakeTokens : ISecureTokenService
    {
        public string Generate() => "raw-token-value-with-enough-length";
        public string Hash(string rawToken) => "hashed-token-value";
    }

    private sealed class FakeLinks : IPublicAppLinkBuilder
    {
        public string Survey(string rawToken) => $"http://app.test/survey/{rawToken[..15]}";
        public string PasswordReset(string email, string token, string tenantSlug) =>
            throw new NotSupportedException();

        public string EmailConfirmation(string email, string token, string tenantSlug) =>
            throw new NotSupportedException();

        public string Invitation(string token) => throw new NotSupportedException();
    }
}
