using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Locations;

public sealed record ListLocationsQuery : IQuery<IReadOnlyList<LocationDto>>;
public sealed record CreateLocationCommand(Guid BusinessId, string Name, string? GooglePlaceId,
    string? WhatsappNumber) : ICommand<Result<LocationDto>>, ITransactionalCommand;
public sealed record UpdateLocationCommand(Guid Id, string Name, string? GooglePlaceId,
    string? WhatsappNumber) : ICommand<Result<LocationDto>>, ITransactionalCommand;
public sealed record SetLocationActiveCommand(Guid Id, bool IsActive)
    : ICommand<Result<bool>>, ITransactionalCommand;

public sealed class LocationRequestValidator : IRequestValidator<CreateLocationCommand>,
    IRequestValidator<UpdateLocationCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateLocationCommand request)
    {
        var errors = ValidateName(request.Name);
        if (request.BusinessId == Guid.Empty) errors["businessId"] = ["İşletme seçimi zorunludur."];
        return errors;
    }
    public IReadOnlyDictionary<string, string[]> Validate(UpdateLocationCommand request) =>
        ValidateName(request.Name);
    private static Dictionary<string, string[]> ValidateName(string name) =>
        string.IsNullOrWhiteSpace(name)
            ? new Dictionary<string, string[]> { ["name"] = ["Şube adı zorunludur."] }
            : [];
}
