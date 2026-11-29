using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Nakama.Api.Modules.Notifications.Infrastructure;

namespace Nakama.Api.Modules.Notifications;

public static class NotificationsModuleExtensions
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddScoped<INotificationWriter, NotificationWriter>();
        services.AddOptions<DesktopPushOptions>().BindConfiguration("WebPush")
            .Validate(options => !options.Enabled || options.IsValid(), "WebPush requires a valid VAPID key pair and contact.")
            .ValidateOnStart();
        services.AddSingleton<IDesktopPushTransport, DesktopPushTransport>();
        services.AddHostedService<DesktopPushWorker>();
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("desktop-notifications", context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));
        });
        return services;
    }

    public static IEndpointRouteBuilder MapNotificationsEndpoints(this IEndpointRouteBuilder app)
    {
        NotificationEndpoints.Map(app);
        DesktopPushEndpoints.Map(app);
        return app;
    }
}
