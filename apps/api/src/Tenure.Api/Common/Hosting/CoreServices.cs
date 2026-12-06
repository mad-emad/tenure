using Microsoft.AspNetCore.Identity;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Email;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Files;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Identity.Domain;

namespace Tenure.Api.Common.Hosting;

/// <summary>The services both the web host and the console commands need (05-architecture.md API-02).</summary>
public static class CoreServices
{
    public static IServiceCollection AddPlatformCoreServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<CurrentUser>();
        services.AddScoped<Access>();
        services.AddScoped<OrgClock>();
        services.AddScoped<RowLocks>();
        services.AddScoped<IActivityLog, ActivityLog>();
        services.AddScoped<INotifier, Notifier>();
        services.AddScoped<IFileStore, DiskFileStore>();
        services.AddScoped<FileUploads>();
        services.AddScoped<FileReadRules>();
        services.AddSingleton<EmailOutbox>();
        services.AddSingleton<IMailDelivery, SmtpMailDelivery>();
        services.AddScoped<IEmailSender, EmailSender>();
        services.AddScoped<SessionIssuer>();

        // Identity's options and its default password hasher, with no user manager or store in
        // use (04-security.md SEC-07, SEC-15, SEC-16).
        services.AddSingleton<IPasswordHasher<Account>, PasswordHasher<Account>>();
        services.Configure<IdentityOptions>(options =>
        {
            options.Password.RequiredLength = 10;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequiredUniqueChars = 1;
            options.Lockout.MaxFailedAccessAttempts = Account.MaxFailedSignIns;
            options.Lockout.DefaultLockoutTimeSpan = Account.LockoutDuration;
        });

        services.AddEndpointGroupServices();
        return services;
    }
}
