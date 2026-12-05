using FastEndpoints;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Collections.Endpoints;

public sealed class GetCollectionDetailsEndpoint(AppDbContext dbContext) 
    : EndpointWithoutRequest<CollectionDetailsResponse>
{
    public override void Configure()
    {
        Get("/api/collections/{id:guid}");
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
        var response = await CollectionMapper.LoadCollectionAsync(dbContext, id, ct);
        if (response is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        await Send.OkAsync(response, ct);
    }
}