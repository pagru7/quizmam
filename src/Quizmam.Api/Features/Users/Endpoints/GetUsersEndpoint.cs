using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Users.Endpoints;

public sealed class GetUsersEndpoint(AppDbContext dbContext) 
    : EndpointWithoutRequest<List<GetUsersResponseItem>>
{
    public override void Configure()
    {
        Get("/api/users");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var users = await dbContext.Users
            .OrderBy(x => x.Name)
            .Select(x => new GetUsersResponseItem(x.Id, x.Name))
            .ToListAsync(ct);

        await Send.OkAsync(users, ct);
    }
}
