using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ReviewPlatform.Application.Abstractions.Environment;

namespace ReviewPlatform.Infrastructure.Environment;

internal sealed class ApplicationEnvironment(IHostEnvironment environment, IConfiguration configuration)
    : IApplicationEnvironment
{
    public bool IsDevelopment => environment.IsDevelopment();
    public bool ExposeOneTimeLinks => configuration.GetValue("Security:ExposeOneTimeLinks",
        environment.IsDevelopment());
}
