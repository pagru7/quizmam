using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Users.Endpoints;

public sealed class GetCurrentUserEndpoint(AppDbContext dbContext) : EndpointWithoutRequest<SelectOrCreateUserResponse>
{
    public override void Configure()
    {
        Get("/api/users/me");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var currentUserId = CurrentUserCookie.Read(HttpContext.Request);
        if (currentUserId is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Id == currentUserId.Value, ct);
        if (user is null)
        {
            CurrentUserCookie.Clear(HttpContext.Response);
            await Send.NotFoundAsync(ct);
            return;
        }

        await Send.OkAsync(new SelectOrCreateUserResponse(user.Id, user.Name), ct);
    }
}
