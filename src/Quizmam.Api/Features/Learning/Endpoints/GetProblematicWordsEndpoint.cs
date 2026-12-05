using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Learning.Endpoints;

public sealed class GetProblematicWordsEndpoint(AppDbContext dbContext) 
    : EndpointWithoutRequest<List<ProblematicWordResponse>>
{
    public override void Configure()
    {
        Get("/api/practice/problematic");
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

        var limit = Query<int?>("limit", false) ?? 10;
        if (limit is not (10 or 20 or 30))
        {
            AddError("Limit must be one of: 10, 20, 30.");
            await Send.ErrorsAsync(400, ct);
            return;
        }

        var stats = await dbContext.WordMistakeStats
            .Where(x => x.UserId == currentUserId.Value)
            .Include(x => x.WordPair)
                .ThenInclude(x => x.Collection)
                    .ThenInclude(x => x.SourceLanguage)
            .Include(x => x.WordPair)
                .ThenInclude(x => x.Collection)
                    .ThenInclude(x => x.TargetLanguage)
            .ToListAsync(ct);

        var response = stats
            .Select(x => new ProblematicWordResponse(
                x.WordPairId,
                x.WordPair.CollectionId,
                x.WordPair.Collection.Name,
                x.WordPair.Collection.SourceLanguage.Name,
                x.WordPair.Collection.TargetLanguage.Name,
                x.WordPair.SourceText,
                x.WordPair.TargetText,
                x.TypoCount,
                x.WrongCount,
                ProblematicWordScore.Calculate(x.WrongCount, x.TypoCount)))
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => stats.First(s => s.WordPairId == x.WordPairId).UpdatedAt)
            .Take(limit)
            .ToList();

        await Send.OkAsync(response, ct);
    }
}