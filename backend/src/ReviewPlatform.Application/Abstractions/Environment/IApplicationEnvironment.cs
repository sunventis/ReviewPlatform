namespace ReviewPlatform.Application.Abstractions.Environment;

public interface IApplicationEnvironment
{
    bool IsDevelopment { get; }
    bool ExposeOneTimeLinks { get; }
}
