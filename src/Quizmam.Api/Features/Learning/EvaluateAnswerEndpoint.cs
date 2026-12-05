using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Learning;

public sealed class EvaluateAnswerEndpoint(AppDbContext dbContext) : Endpoint<EvaluateAnswerRequest, EvaluateAnswerResponse>
{
    public override void Configure()
    {
        Post("/api/learning/evaluate");
        AllowAnonymous();
    }

    public override async Task HandleAsync(EvaluateAnswerRequest req, CancellationToken ct)
    {
        var currentUserId = CurrentUserCookie.Read(HttpContext.Request);
        if (currentUserId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var wordPair = await dbContext.WordPairs
            .Include(x => x.Collection)
            .FirstOrDefaultAsync(x => x.Id == req.WordPairId, ct);
        if (wordPair is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var sourceToTarget = req.Direction.Equals("source-to-target", StringComparison.OrdinalIgnoreCase);
        var expected = sourceToTarget ? wordPair.TargetText : wordPair.SourceText;
        var outcome = AnswerEvaluationService.ClassifyAnswer(expected, req.EnteredText);

        if (outcome != AnswerOutcome.Correct)
        {
            await LearningStats.UpsertMistakeStatAsync(dbContext, currentUserId.Value, wordPair.Id, outcome, ct);
            await dbContext.SaveChangesAsync(ct);
        }

        await Send.OkAsync(new EvaluateAnswerResponse(wordPair.Id, expected, req.EnteredText, outcome.ToString().ToLowerInvariant()), ct);
    }
}