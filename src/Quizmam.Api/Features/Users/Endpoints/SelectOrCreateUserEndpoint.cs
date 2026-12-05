using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Domain;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Users.Endpoints;

public sealed class SelectOrCreateUserEndpoint(AppDbContext dbContext) : Endpoint<SelectOrCreateUserRequest, SelectOrCreateUserResponse>
{
    public override void Configure()
    {
        Post("/api/users/select-or-create");
        AllowAnonymous();
    }

    public override async Task HandleAsync(SelectOrCreateUserRequest req, CancellationToken ct)
    {
        var name = req.Name.Trim();
        var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Name == name, ct);
        if (user is null)
        {
            user = new User { Name = name };
            dbContext.Users.Add(user);
            try
            {
                await dbContext.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                user = await dbContext.Users.FirstAsync(x => x.Name == name, ct);
            }
        }

        CurrentUserCookie.Set(HttpContext.Response, user.Id);
        await Send.OkAsync(new SelectOrCreateUserResponse(user.Id, user.Name), ct);
    }
}
