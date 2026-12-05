using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Collections.Endpoints;

public sealed class GetCollectionStatsEndpoint(AppDbContext dbContext) 
    : EndpointWithoutRequest<CollectionStatsResponse>
{
    public override void Configure()
    {
        Get("/api/tests/collections/{id:guid}/stats");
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

        var collectionId = Route<Guid>("id");
        var sessions = await dbContext.TestSessions
            .Where(x => x.CollectionId == collectionId)
            .ToListAsync(ct);

        var response = new CollectionStatsResponse(
            sessions.Count,
            sessions.Sum(x => x.CorrectCount),
            sessions.Sum(x => x.TypoCount),
            sessions.Sum(x => x.WrongCount),
            sessions.Count == 0 ? 0 : sessions.Average(x => x.ScorePercent));

        await Send.OkAsync(response, ct);
    }
}