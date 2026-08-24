using ReviewPlatform.Api.Security;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ReviewPlatform.Domain.Subscriptions;
using Microsoft.AspNetCore.Authorization;

namespace ReviewPlatform.Api.Middleware;

public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ITenantContextInitializer tenantInitializer,
        ApplicationDbContext dbContext)
    {
        // Login, CSRF and account-recovery endpoints must remain reachable even when
        // the browser carries an expired or legacy authenticated cookie.
        if (context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true && !context.User.IsInRole(PlatformRoles.PlatformAdmin))
        {
            var rawTenantId = context.User.FindFirst(CustomClaimTypes.TenantId)?.Value;
            if (!Guid.TryParse(rawTenantId, out var tenantId) || tenantId == Guid.Empty)
            {
                await Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "İşletme bilgisi bulunamadı.",
                    type: "https://httpstatuses.com/403")
                    .ExecuteAsync(context);
                return;
            }

            tenantInitializer.Set(tenantId);
            var rawUserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            var tenantEnabled = await (from tenant in dbContext.Tenants.AsNoTracking()
                join subscription in dbContext.TenantSubscriptions.AsNoTracking() on tenant.Id equals subscription.TenantId
                where tenant.Id == tenantId && tenant.IsActive && subscription.Status != SubscriptionStatus.Canceled
                select tenant.Id).AnyAsync();
            if (!tenantEnabled || !Guid.TryParse(rawUserId, out var userId) || !await dbContext.TenantMemberships.IgnoreQueryFilters()
                    .AnyAsync(x => x.TenantId == tenantId && x.UserId == userId && x.IsActive))
            {
                await Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "Oturumunuz artık aktif değil. Lütfen yeniden giriş yapın.").ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }
}
