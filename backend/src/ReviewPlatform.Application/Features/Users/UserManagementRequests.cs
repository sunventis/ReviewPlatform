using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Application.Features.Users;

public sealed record ListUsersQuery : IQuery<IReadOnlyList<UserMembershipDto>>;

public sealed record CreateInvitationCommand(string Email, TenantRole Role, bool AllLocations,
    IReadOnlyCollection<Guid>? LocationIds, Guid ActorId, bool ActorIsManager)
    : ICommand<Result<InvitationResponse>>, ITransactionalCommand;

public sealed record AcceptInvitationCommand(string Token, string DisplayName, string Password)
    : ICommand<Result<AcceptedUserResponse>>, ITransactionalCommand;

public sealed record UpdateMembershipCommand(Guid MembershipId, TenantRole Role, bool AllLocations,
    IReadOnlyCollection<Guid>? LocationIds, bool ActorIsManager)
    : ICommand<Result<bool>>, ITransactionalCommand;

public sealed record SetMembershipActiveCommand(Guid MembershipId, bool IsActive, Guid ActorId)
    : ICommand<Result<bool>>, ITransactionalCommand;

public sealed record RevokeUserSessionsCommand(Guid MembershipId, Guid ActorId)
    : ICommand<Result<bool>>;

public sealed class CreateInvitationValidator : IRequestValidator<CreateInvitationCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateInvitationCommand request) =>
        System.Net.Mail.MailAddress.TryCreate(request.Email, out _)
            ? new Dictionary<string, string[]>()
            : new Dictionary<string, string[]> { ["email"] = ["Geçerli bir e-posta adresi zorunludur."] };
}

public sealed class AcceptInvitationValidator : IRequestValidator<AcceptInvitationCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(AcceptInvitationCommand request) =>
        string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.DisplayName) ||
        string.IsNullOrWhiteSpace(request.Password)
            ? new Dictionary<string, string[]>
                { ["invitation"] = ["Davet kodu, ad soyad ve parola zorunludur."] }
            : new Dictionary<string, string[]>();
}
