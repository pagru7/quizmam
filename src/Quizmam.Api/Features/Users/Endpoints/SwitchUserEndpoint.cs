using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Users.Endpoints;

public sealed class SwitchUserEndpoint(AppDbContext dbContext) : Endpoint<SelectOrCreateUserRequest, SelectOrCreateUserResponse>
{
    public override void Configure()
    {
        Post("/api/users/switch");
        AllowAnonymous();
    }

    public override async Task HandleAsync(SelectOrCreateUserRequest req, CancellationToken ct)
    {
        var name = req.Name.Trim();
        var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Name == name, ct);
        if (user is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        CurrentUserCookie.Set(HttpContext.Response, user.Id);
        await Send.OkAsync(new SelectOrCreateUserResponse(user.Id, user.Name), ct);
    }
}
