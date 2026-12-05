using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Collections.Endpoints;

public sealed class DeleteCollectionEndpoint(AppDbContext dbContext) 
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/api/collections/{id:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var currentUserId = CurrentUserCookie.Read(HttpContext.Request);
        if (currentUserId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var id = Route<Guid>("id");
        var collection = await dbContext.Collections.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (collection is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        if (collection.OwnerId != currentUserId.Value)
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        dbContext.Collections.Remove(collection);
        await dbContext.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}