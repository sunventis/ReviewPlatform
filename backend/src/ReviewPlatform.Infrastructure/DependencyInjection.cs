using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Abstractions.Security;
using ReviewPlatform.Infrastructure.Health;
using ReviewPlatform.Infrastructure.Identity;
using ReviewPlatform.Infrastructure.Persistence;
using ReviewPlatform.Infrastructure.Tenancy;
using ReviewPlatform.Infrastructure.Time;
using ReviewPlatform.Infrastructure.Security;
using ReviewPlatform.Infrastructure.Operations;
using ReviewPlatform.Domain.Authorization;
using System.Security.Claims;
using ReviewPlatform.Application.Abstractions.Persistence;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Infrastructure.Messaging;
using ReviewPlatform.Application.Abstractions.Links;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Features.QrCodes.Create;
using ReviewPlatform.Infrastructure.Links;
using ReviewPlatform.Infrastructure.Persistence.Repositories;
using ReviewPlatform.Application.Features.Feedback.Submit;
using ReviewPlatform.Application.Abstractions.Environment;
using ReviewPlatform.Application.Features.Tenants.Create;
using ReviewPlatform.Infrastructure.Environment;
using ReviewPlatform.Application.Features.Tenants.CreateOwnerOnboarding;
using ReviewPlatform.Application.Features.Businesses;
using ReviewPlatform.Application.Features.Locations;
using ReviewPlatform.Application.Features.Touchpoints;
using ReviewPlatform.Application.Features.QrCodes.Manage;
using ReviewPlatform.Application.Features.PublicSurveys;
using ReviewPlatform.Application.Features.Authentication;
using ReviewPlatform.Application.Features.Users;
using ReviewPlatform.Application.Features.Feedback.Manage;
using ReviewPlatform.Application.Features.Platform;
using ReviewPlatform.Application.Features.Operations;
using ReviewPlatform.Application.Features.Privacy;

namespace ReviewPlatform.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        var secureCookies = configuration.GetValue("Security:SecureCookies", !environment.IsDevelopment());
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)
                   .EnableRetryOnFailure()));
        services.AddHttpContextAccessor();
        services.Configure<OutboxOptions>(configuration.GetSection(OutboxOptions.SectionName));
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.Configure<BackupOptions>(configuration.GetSection(BackupOptions.SectionName));
        services.Configure<MonitoringOptions>(configuration.GetSection(MonitoringOptions.SectionName));
        services.Configure<DataRetentionOptions>(configuration.GetSection(DataRetentionOptions.SectionName));
        services.AddHttpClient("operations-alerts", client => client.Timeout = TimeSpan.FromSeconds(10));
        services.AddScoped<EmailSender>();
        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<DatabaseBackupWorker>();
        services.AddHostedService<OperationsMonitorWorker>();
        services.AddHostedService<DataRetentionWorker>();

        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddErrorDescriber<TurkishIdentityErrorDescriber>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(cookie =>
        {
            cookie.Cookie.Name = secureCookies ? "__Host-reviewplatform" : "reviewplatform";
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SecurePolicy = secureCookies
                ? Microsoft.AspNetCore.Http.CookieSecurePolicy.Always
                : Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
            cookie.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
            cookie.SlidingExpiration = true;
            cookie.ExpireTimeSpan = TimeSpan.FromHours(8);
        });
        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.Zero;
            options.OnRefreshingPrincipal = context =>
            {
                var currentPrincipal = context.CurrentPrincipal;
                var tenantId = currentPrincipal?.FindFirst(CustomClaimTypes.TenantId)?.Value;
                if (string.IsNullOrWhiteSpace(tenantId) || currentPrincipal is null ||
                    context.NewPrincipal?.Identity is not ClaimsIdentity identity)
                    return Task.CompletedTask;

                identity.AddClaim(new Claim(CustomClaimTypes.TenantId, tenantId));
                var tenantRole = currentPrincipal.FindAll(ClaimTypes.Role)
                    .Select(x => x.Value)
                    .FirstOrDefault(x => x is PlatformRoles.TenantOwner or PlatformRoles.Manager
                        or PlatformRoles.Staff or PlatformRoles.Analyst);
                if (tenantRole is not null && !context.NewPrincipal.IsInRole(tenantRole))
                    identity.AddClaim(new Claim(ClaimTypes.Role, tenantRole));

                return Task.CompletedTask;
            };
        });

        services.AddScoped<CurrentTenant>();
        services.AddScoped<ICurrentTenant>(provider => provider.GetRequiredService<CurrentTenant>());
        services.AddScoped<ITenantContextInitializer>(provider => provider.GetRequiredService<CurrentTenant>());
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<ISecureTokenService, SecureTokenService>();
        services.AddSingleton<IAbuseSignalHasher, AbuseSignalHasher>();
        services.AddHttpContextAccessor();
        services.AddSingleton<IPublicAppLinkBuilder, PublicAppLinkBuilder>();
        services.AddSingleton<IApplicationEnvironment, ApplicationEnvironment>();
        services.AddScoped<ISender, MediatorSender>();
        services.AddScoped<ITransactionExecutor, EfTransactionExecutor>();
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        services.AddScoped<ICreateQrCodeRepository, CreateQrCodeRepository>();
        services.AddScoped<IRequestHandler<CreateQrCodeCommand, Result<CreateQrCodeResponse>>,
            CreateQrCodeCommandHandler>();
        services.AddScoped<IRequestValidator<CreateQrCodeCommand>, CreateQrCodeValidator>();
        services.AddScoped<ISubmitFeedbackRepository, SubmitFeedbackRepository>();
        services.AddScoped<IRequestHandler<SubmitFeedbackCommand, Result<SubmitFeedbackResponse>>,
            SubmitFeedbackCommandHandler>();
        services.AddScoped<IRequestValidator<SubmitFeedbackCommand>, SubmitFeedbackValidator>();
        services.AddScoped<ITenantProvisioningRepository, TenantProvisioningRepository>();
        services.AddScoped<IUserAccountProvisioner, UserAccountProvisioner>();
        services.AddScoped<IRequestHandler<CreateTenantCommand, Result<CreateTenantResponse>>,
            CreateTenantCommandHandler>();
        services.AddScoped<IRequestValidator<CreateTenantCommand>, CreateTenantValidator>();
        services.AddScoped<IRequestHandler<CreateOwnerOnboardingCommand, Result<CreateOwnerOnboardingResponse>>,
            CreateOwnerOnboardingCommandHandler>();
        services.AddScoped<IBusinessRepository, BusinessRepository>();
        services.AddScoped<IRequestHandler<ListBusinessesQuery, IReadOnlyList<BusinessDto>>, ListBusinessesQueryHandler>();
        services.AddScoped<IRequestHandler<GetBusinessQuery, Result<BusinessDto>>, GetBusinessQueryHandler>();
        services.AddScoped<IRequestHandler<CreateBusinessCommand, Result<BusinessDto>>, CreateBusinessCommandHandler>();
        services.AddScoped<IRequestHandler<UpdateBusinessCommand, Result<BusinessDto>>, UpdateBusinessCommandHandler>();
        services.AddScoped<IRequestHandler<SetBusinessActiveCommand, Result<bool>>,
            SetBusinessActiveCommandHandler>();
        services.AddScoped<IRequestValidator<CreateBusinessCommand>, BusinessRequestValidator>();
        services.AddScoped<IRequestValidator<UpdateBusinessCommand>, BusinessRequestValidator>();
        services.AddScoped<ILocationRepository, LocationRepository>();
        services.AddScoped<IRequestHandler<ListLocationsQuery, IReadOnlyList<LocationDto>>, ListLocationsQueryHandler>();
        services.AddScoped<IRequestHandler<CreateLocationCommand, Result<LocationDto>>, CreateLocationCommandHandler>();
        services.AddScoped<IRequestHandler<UpdateLocationCommand, Result<LocationDto>>, UpdateLocationCommandHandler>();
        services.AddScoped<IRequestHandler<SetLocationActiveCommand, Result<bool>>,
            SetLocationActiveCommandHandler>();
        services.AddScoped<IRequestValidator<CreateLocationCommand>, LocationRequestValidator>();
        services.AddScoped<IRequestValidator<UpdateLocationCommand>, LocationRequestValidator>();
        services.AddScoped<ITouchpointRepository, TouchpointRepository>();
        services.AddScoped<IRequestHandler<ListTouchpointsQuery, Result<IReadOnlyList<TouchpointDto>>>,
            ListTouchpointsQueryHandler>();
        services.AddScoped<IRequestHandler<CreateTouchpointCommand, Result<TouchpointDto>>,
            CreateTouchpointCommandHandler>();
        services.AddScoped<IRequestHandler<UpdateTouchpointCommand, Result<TouchpointDto>>,
            UpdateTouchpointCommandHandler>();
        services.AddScoped<IRequestHandler<SetTouchpointActiveCommand, Result<bool>>,
            SetTouchpointActiveCommandHandler>();
        services.AddScoped<IRequestValidator<CreateTouchpointCommand>, TouchpointRequestValidator>();
        services.AddScoped<IRequestValidator<UpdateTouchpointCommand>, TouchpointRequestValidator>();
        services.AddScoped<IQrCodeManagementRepository, QrCodeManagementRepository>();
        services.AddScoped<IRequestHandler<ListQrCodesQuery, Result<IReadOnlyList<QrCodeDto>>>,
            ListQrCodesQueryHandler>();
        services.AddScoped<IRequestHandler<RevokeQrCodeCommand, Result<bool>>, RevokeQrCodeCommandHandler>();
        services.AddScoped<IPublicSurveyRepository, PublicSurveyRepository>();
        services.AddScoped<IRequestHandler<ResolveSurveyQuery, Result<ResolvedSurveyResponse>>,
            ResolveSurveyQueryHandler>();
        services.AddScoped<IRequestHandler<StartSurveySessionCommand, Result<StartSurveySessionResponse>>,
            StartSurveySessionCommandHandler>();
        services.AddScoped<IRequestValidator<StartSurveySessionCommand>, StartSurveySessionValidator>();
        services.AddScoped<IRequestHandler<TrackReviewLinkClickCommand, Result<bool>>,
            TrackReviewLinkClickCommandHandler>();
        services.AddScoped<IRequestValidator<TrackReviewLinkClickCommand>, TrackReviewLinkClickValidator>();
        services.AddScoped<IAuthenticationIdentityGateway, AuthenticationIdentityGateway>();
        services.AddScoped<IAuthenticationRepository, AuthenticationRepository>();
        services.AddScoped<IRequestHandler<LoginCommand, Result<LoginResponse>>, LoginCommandHandler>();
        services.AddScoped<IRequestHandler<LogoutCommand, Result<bool>>, LogoutCommandHandler>();
        services.AddScoped<IRequestHandler<ForgotPasswordCommand, Result<bool>>, ForgotPasswordCommandHandler>();
        services.AddScoped<IRequestHandler<ResetPasswordCommand, Result<bool>>, ResetPasswordCommandHandler>();
        services.AddScoped<IRequestHandler<RequestEmailConfirmationCommand, Result<bool>>,
            RequestEmailConfirmationCommandHandler>();
        services.AddScoped<IRequestHandler<ConfirmEmailCommand, Result<bool>>, ConfirmEmailCommandHandler>();
        services.AddScoped<IRequestValidator<LoginCommand>, LoginCommandValidator>();
        services.AddScoped<IRequestValidator<ResetPasswordCommand>, ResetPasswordCommandValidator>();
        services.AddScoped<IRequestValidator<ConfirmEmailCommand>, ConfirmEmailCommandValidator>();
        services.AddScoped<IUserManagementIdentityGateway, UserManagementIdentityGateway>();
        services.AddScoped<IUserManagementRepository, UserManagementRepository>();
        services.AddScoped<IRequestHandler<ListUsersQuery, IReadOnlyList<UserMembershipDto>>,
            ListUsersQueryHandler>();
        services.AddScoped<IRequestHandler<CreateInvitationCommand, Result<InvitationResponse>>,
            CreateInvitationCommandHandler>();
        services.AddScoped<IRequestHandler<AcceptInvitationCommand, Result<AcceptedUserResponse>>,
            AcceptInvitationCommandHandler>();
        services.AddScoped<IRequestHandler<UpdateMembershipCommand, Result<bool>>,
            UpdateMembershipCommandHandler>();
        services.AddScoped<IRequestHandler<SetMembershipActiveCommand, Result<bool>>,
            SetMembershipActiveCommandHandler>();
        services.AddScoped<IRequestHandler<RevokeUserSessionsCommand, Result<bool>>,
            RevokeUserSessionsCommandHandler>();
        services.AddScoped<IRequestValidator<CreateInvitationCommand>, CreateInvitationValidator>();
        services.AddScoped<IRequestValidator<AcceptInvitationCommand>, AcceptInvitationValidator>();
        services.AddScoped<IFeedbackManagementRepository, FeedbackManagementRepository>();
        services.AddScoped<IRequestHandler<ListFeedbackQuery, Result<FeedbackListResponse>>,
            ListFeedbackQueryHandler>();
        services.AddScoped<IRequestHandler<GetFeedbackQuery, Result<FeedbackDetailsDto>>,
            GetFeedbackQueryHandler>();
        services.AddScoped<IRequestHandler<ChangeFeedbackStatusCommand, Result<bool>>,
            ChangeFeedbackStatusCommandHandler>();
        services.AddScoped<IRequestHandler<AddFeedbackNoteCommand, Result<FeedbackNoteResponse>>,
            AddFeedbackNoteCommandHandler>();
        services.AddScoped<IRequestHandler<GetFeedbackOverviewQuery, FeedbackOverviewResponse>,
            GetFeedbackOverviewQueryHandler>();
        services.AddScoped<IRequestValidator<ListFeedbackQuery>, ListFeedbackValidator>();
        services.AddScoped<IRequestValidator<ChangeFeedbackStatusCommand>,
            ChangeFeedbackStatusValidator>();
        services.AddScoped<IRequestValidator<AddFeedbackNoteCommand>, AddFeedbackNoteValidator>();
        services.AddScoped<IPlatformBootstrapGateway, PlatformBootstrapGateway>();
        services.AddScoped<IPlatformManagementRepository, PlatformManagementRepository>();
        services.AddScoped<IRequestHandler<BootstrapAdminCommand, Result<BootstrapAdminResponse>>,
            BootstrapAdminCommandHandler>();
        services.AddScoped<IRequestHandler<ListPlatformTenantsQuery, IReadOnlyList<PlatformTenantDto>>,
            ListPlatformTenantsQueryHandler>();
        services.AddScoped<IRequestHandler<SetTenantActiveCommand, Result<bool>>,
            SetTenantActiveCommandHandler>();
        services.AddScoped<IRequestHandler<UpdateTenantSubscriptionCommand, Result<bool>>,
            UpdateTenantSubscriptionCommandHandler>();
        services.AddScoped<IRequestHandler<GetTenantUsageQuery, Result<TenantUsageResponse>>,
            GetTenantUsageQueryHandler>();
        services.AddScoped<IRequestHandler<GetSupportDiagnosticsQuery, Result<SupportDiagnosticsResponse>>,
            GetSupportDiagnosticsQueryHandler>();
        services.AddScoped<IRequestValidator<BootstrapAdminCommand>, BootstrapAdminValidator>();
        services.AddScoped<IRequestValidator<UpdateTenantSubscriptionCommand>,
            UpdateTenantSubscriptionValidator>();
        services.AddScoped<IOperationsRepository, OperationsRepository>();
        services.AddScoped<IRequestHandler<GetOperationsSummaryQuery, OperationsSummaryResponse>,
            GetOperationsSummaryQueryHandler>();
        services.AddScoped<IRequestHandler<ListOutboxQuery, OutboxListResponse>,
            ListOutboxQueryHandler>();
        services.AddScoped<IRequestHandler<RetryOutboxCommand, Result<bool>>,
            RetryOutboxCommandHandler>();
        services.AddScoped<IRequestHandler<ListAuditLogsQuery, AuditLogListResponse>,
            ListAuditLogsQueryHandler>();
        services.AddScoped<IPrivacyRepository, PrivacyRepository>();
        services.AddScoped<IRequestHandler<AnonymizeFeedbackCommand, Result<bool>>,
            AnonymizeFeedbackCommandHandler>();
        services.AddScoped<IRequestHandler<ExportTenantDataCommand, Result<TenantExportResponse>>,
            ExportTenantDataCommandHandler>();

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("sql-server", tags: ["ready"])
            .AddCheck<OutboxHealthCheck>("outbox", tags: ["ready"]);
        return services;
    }
}
