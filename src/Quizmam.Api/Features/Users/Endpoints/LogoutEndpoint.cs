using FastEndpoints;
using Quizmam.Api.Common;

namespace Quizmam.Api.Features.Users.Endpoints;

public sealed class LogoutEndpoint : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/api/users/logout");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        CurrentUserCookie.Clear(HttpContext.Response);
        await Send.NoContentAsync(ct);
    }
}