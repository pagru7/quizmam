using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Domain;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Learning;

public static class LearningStats
{
    public static async Task UpsertMistakeStatAsync(AppDbContext dbContext, Guid userId, Guid wordPairId, AnswerOutcome outcome, CancellationToken ct)
    {
        var stat = dbContext.WordMistakeStats.Local.FirstOrDefault(x => x.UserId == userId && x.WordPairId == wordPairId)
            ?? await dbContext.WordMistakeStats.FirstOrDefaultAsync(x => x.UserId == userId && x.WordPairId == wordPairId, ct);

        if (outcome == AnswerOutcome.Correct)
        {
            if (stat is null)
            {
                return;
            }

            if (stat.WrongCount > 0)
            {
                stat.WrongCount -= 1;
            }
            else if (stat.TypoCount > 0)
            {
                stat.TypoCount -= 1;
            }

            if (stat.WrongCount <= 0 && stat.TypoCount <= 0)
            {
                dbContext.WordMistakeStats.Remove(stat);
            }
            else
            {
                stat.UpdatedAt = DateTime.UtcNow;
            }

            return;
        }

        if (stat is null)
        {
            stat = new WordMistakeStat
            {
                UserId = userId,
                WordPairId = wordPairId,
                TypoCount = outcome == AnswerOutcome.Typo ? 1 : 0,
                WrongCount = outcome == AnswerOutcome.Wrong ? 1 : 0,
                UpdatedAt = DateTime.UtcNow
            };
            dbContext.WordMistakeStats.Add(stat);
            return;
        }

        if (outcome == AnswerOutcome.Typo)
        {
            stat.TypoCount += 1;
        }
        else if (outcome == AnswerOutcome.Wrong)
        {
            stat.WrongCount += 1;
        }

        stat.UpdatedAt = DateTime.UtcNow;
    }
}