using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Tenants.CreateOwnerOnboarding;

public sealed record CreateOwnerOnboardingCommand(Guid TenantId)
    : ICommand<Result<CreateOwnerOnboardingResponse>>, ITransactionalCommand;

public sealed record CreateOwnerOnboardingResponse(string Recipient, string? OnboardingUrl);
