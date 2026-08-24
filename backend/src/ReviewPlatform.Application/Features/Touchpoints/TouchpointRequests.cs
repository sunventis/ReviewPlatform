using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.Touchpoints;

public sealed record ListTouchpointsQuery(Guid? LocationId)
    : IQuery<Result<IReadOnlyList<TouchpointDto>>>;
public sealed record CreateTouchpointCommand(Guid LocationId, string Name, string Code,
    TouchpointType Type) : ICommand<Result<TouchpointDto>>, ITransactionalCommand;
public sealed record UpdateTouchpointCommand(Guid Id, string Name, string Code,
    TouchpointType Type) : ICommand<Result<TouchpointDto>>, ITransactionalCommand;
public sealed record SetTouchpointActiveCommand(Guid Id, bool IsActive)
    : ICommand<Result<bool>>, ITransactionalCommand;

public sealed class TouchpointRequestValidator : IRequestValidator<CreateTouchpointCommand>,
    IRequestValidator<UpdateTouchpointCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateTouchpointCommand request)
    {
        var errors = ValidateValues(request.Name, request.Code, request.Type);
        if (request.LocationId == Guid.Empty) errors["locationId"] = ["Şube seçimi zorunludur."];
        return errors;
    }
    public IReadOnlyDictionary<string, string[]> Validate(UpdateTouchpointCommand request) =>
        ValidateValues(request.Name, request.Code, request.Type);

    private static Dictionary<string, string[]> ValidateValues(string name, string code, TouchpointType type)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name)) errors["name"] = ["Masa adı zorunludur."];
        if (string.IsNullOrWhiteSpace(code)) errors["code"] = ["Masa kodu zorunludur."];
        if (!Enum.IsDefined(type)) errors["type"] = ["Masa türü geçersizdir."];
        return errors;
    }
}
