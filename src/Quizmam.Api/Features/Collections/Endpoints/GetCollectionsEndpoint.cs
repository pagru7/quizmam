using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Collections.Endpoints;

public sealed class GetCollectionsEndpoint(AppDbContext dbContext) 
    : EndpointWithoutRequest<List<CollectionSummaryResponse>>
{
    public override void Configure()
    {
        Get("/api/collections");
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

        var scope = Query<string>("scope", isRequired: false)?.Trim().ToLowerInvariant() ?? "my";
        var query = dbContext.Collections
            .Include(x => x.Owner)
            .Include(x => x.SourceLanguage)
            .Include(x => x.TargetLanguage)
            .Include(x => x.WordPairs)
            .Include(x => x.TestSessions)
            .AsQueryable();

        if (scope == "my")
        {
            query = query.Where(x => x.OwnerId == currentUserId.Value);
        }

        var result = await query
            .OrderByDescending(x => x.UpdatedAt)
            .Select(x => new CollectionSummaryResponse(
                x.Id,
                x.Name,
                x.Owner.Name,
                x.SourceLanguage.Name,
                x.TargetLanguage.Name,
                x.WordPairs.Count,
                x.TestSessions.Count,
                x.TestSessions.Count == 0 ? 0 : x.TestSessions.Average(t => t.ScorePercent)))
            .ToListAsync(ct);

        await Send.OkAsync(result, ct);
    }
}