using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Domain;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Learning;

public sealed class SubmitTestEndpoint(AppDbContext dbContext) : Endpoint<SubmitTestRequest, SubmitTestResponse>
{
    public override void Configure()
    {
        Post("/api/tests/submit");
        AllowAnonymous();
    }

    public override async Task HandleAsync(SubmitTestRequest req, CancellationToken ct)
    {
        var currentUserId = CurrentUserCookie.Read(HttpContext.Request);
        if (currentUserId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var collection = await dbContext.Collections
            .Include(x => x.WordPairs)
            .FirstOrDefaultAsync(x => x.Id == req.CollectionId, ct);
        if (collection is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var indexedPairs = collection.WordPairs.ToDictionary(x => x.Id);
        var evaluated = new List<(Guid wordPairId, string expected, string entered, AnswerOutcome outcome, string direction)>();
        foreach (var answer in req.Answers)
        {
            if (!indexedPairs.TryGetValue(answer.WordPairId, out var pair))
            {
                continue;
            }

            var sourceToTarget = answer.PromptDirection.Equals("source-to-target", StringComparison.OrdinalIgnoreCase);
            var expected = sourceToTarget ? pair.TargetText : pair.SourceText;
            var outcome = AnswerEvaluationService.ClassifyAnswer(expected, answer.EnteredText);
            evaluated.Add((pair.Id, expected, answer.EnteredText, outcome, answer.PromptDirection));
        }

        if (evaluated.Count == 0)
        {
            AddError("No valid answers were submitted.");
            await Send.ErrorsAsync(400, ct);
            return;
        }

        var correctCount = evaluated.Count(x => x.outcome == AnswerOutcome.Correct);
        var typoCount = evaluated.Count(x => x.outcome == AnswerOutcome.Typo);
        var wrongCount = evaluated.Count(x => x.outcome == AnswerOutcome.Wrong);
        var scorePercent = (double)correctCount / evaluated.Count * 100d;

        var session = new TestSession
        {
            UserId = currentUserId.Value,
            CollectionId = collection.Id,
            FinishedAt = DateTime.UtcNow,
            TotalQuestions = evaluated.Count,
            CorrectCount = correctCount,
            TypoCount = typoCount,
            WrongCount = wrongCount,
            ScorePercent = scorePercent
        };
        dbContext.TestSessions.Add(session);
        await dbContext.SaveChangesAsync(ct);

        foreach (var answer in evaluated)
        {
            dbContext.TestAnswers.Add(new TestAnswer
            {
                SessionId = session.Id,
                WordPairId = answer.wordPairId,
                PromptDirection = answer.direction,
                ExpectedText = answer.expected,
                EnteredText = answer.entered,
                Outcome = answer.outcome.ToString().ToLowerInvariant()
            });

            if (answer.outcome != AnswerOutcome.Correct)
            {
                await LearningStats.UpsertMistakeStatAsync(dbContext, currentUserId.Value, answer.wordPairId, answer.outcome, ct);
            }
        }

        await dbContext.SaveChangesAsync(ct);

        var response = new SubmitTestResponse(
            session.Id,
            evaluated.Count,
            correctCount,
            typoCount,
            wrongCount,
            scorePercent,
            evaluated.Select(x => new SubmitTestAnswerResponse(
                x.wordPairId,
                x.expected,
                x.entered,
                x.outcome.ToString().ToLowerInvariant())).ToList());

        await Send.OkAsync(response, ct);
    }
}