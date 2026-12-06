using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Identity.Invitations;
using Tenure.Api.Features.Identity.PasswordResets;
using Tenure.Api.Features.Identity.Passwords;
using Tenure.Api.Features.Identity.Sessions;

namespace Tenure.Api.Features.Identity;

/// <summary>The Identity module's route groups (05-architecture.md API-56, API-77).</summary>
public sealed class IdentityEndpoints : IEndpointGroup
{
    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<AccountLookup>();
        services.AddScoped<TokenCompletion>();
        services.AddScoped<IDailyTask, IdentityDailyTask>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var session = app.MapApiGroup("session", tag: "identity");
        SignIn.Map(session);
        GetSession.Map(session);
        SignOut.Map(session);

        var resets = app.MapApiGroup("password-resets", tag: "identity");
        RequestPasswordReset.Map(resets);
        CompletePasswordReset.Map(resets);

        var invitations = app.MapApiGroup("invitations", tag: "identity");
        PreviewInvitation.Map(invitations);
        AcceptInvitation.Map(invitations);

        var ownCredentials = app.MapApiGroup("me/password", tag: "identity");
        ChangeOwnPassword.Map(ownCredentials);
    }
}
