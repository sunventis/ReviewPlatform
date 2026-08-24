using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Tenants.Create;

public sealed record CreateTenantCommand(string Name, string Slug, string OwnerEmail,
    string OwnerDisplayName) : ICommand<Result<CreateTenantResponse>>, ITransactionalCommand;

public sealed record CreateTenantResponse(Guid Id, string Name, string Slug, Guid OwnerId,
    string Recipient, string? OnboardingUrl);
