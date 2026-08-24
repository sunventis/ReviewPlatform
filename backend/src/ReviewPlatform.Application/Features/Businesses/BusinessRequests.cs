using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Businesses;

public sealed record ListBusinessesQuery : IQuery<IReadOnlyList<BusinessDto>>;
public sealed record GetBusinessQuery(Guid Id) : IQuery<Result<BusinessDto>>;
public sealed record CreateBusinessCommand(string Name, string Slug)
    : ICommand<Result<BusinessDto>>, ITransactionalCommand;
public sealed record UpdateBusinessCommand(Guid Id, string Name, string Slug)
    : ICommand<Result<BusinessDto>>, ITransactionalCommand;
public sealed record SetBusinessActiveCommand(Guid Id, bool IsActive)
    : ICommand<Result<bool>>, ITransactionalCommand;

public sealed class BusinessRequestValidator : IRequestValidator<CreateBusinessCommand>,
    IRequestValidator<UpdateBusinessCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateBusinessCommand request) =>
        ValidateValues(request.Name, request.Slug);
    public IReadOnlyDictionary<string, string[]> Validate(UpdateBusinessCommand request) =>
        ValidateValues(request.Name, request.Slug);

    private static IReadOnlyDictionary<string, string[]> ValidateValues(string name, string slug)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name)) errors["name"] = ["İşletme adı zorunludur."];
        if (string.IsNullOrWhiteSpace(slug) || slug.Any(x => !char.IsAsciiLetterOrDigit(x) && x != '-'))
            errors["slug"] = ["İşletme kodu yalnızca küçük harf, rakam ve tire içerebilir."];
        return errors;
    }
}
