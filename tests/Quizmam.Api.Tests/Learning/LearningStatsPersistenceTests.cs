using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Domain;
using Quizmam.Api.Features.Collections;
using Quizmam.Api.Features.Learning;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Tests.Learning;

public class LearningStatsPersistenceTests
{
    private static async Task<(SqliteConnection Connection, AppDbContext Db, User User, Collection Collection, WordPair FirstPair, WordPair SecondPair)> CreateSeededContextAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var user = new User { Name = "Tester" };
        var sourceLang = new Language { Name = "Polski" };
        var targetLang = new Language { Name = "Angielski" };
        var collection = new Collection
        {
            Name = "Basics",
            Owner = user,
            SourceLanguage = sourceLang,
            TargetLanguage = targetLang
        };
        var firstPair = new WordPair { Collection = collection, SourceText = "kot", TargetText = "cat", SortOrder = 0 };
        var secondPair = new WordPair { Collection = collection, SourceText = "pies", TargetText = "dog", SortOrder = 1 };

        db.AddRange(user, sourceLang, targetLang, collection, firstPair, secondPair);
        await db.SaveChangesAsync();

        return (connection, db, user, collection, firstPair, secondPair);
    }

    [Fact]
    public async Task UpsertMistakeStatAsync_WhenSaved_PersistsAndIncrementsCounts()
    {
        var (connection, db, user, _, firstPair, _) = await CreateSeededContextAsync();
        await using var _conn = connection;
        await using var _db = db;

        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Wrong, CancellationToken.None);
        await db.SaveChangesAsync();

        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Typo, CancellationToken.None);
        await db.SaveChangesAsync();

        var saved = await db.WordMistakeStats.AsNoTracking()
            .SingleAsync(x => x.UserId == user.Id && x.WordPairId == firstPair.Id);

        Assert.Equal(1, saved.WrongCount);
        Assert.Equal(1, saved.TypoCount);
    }

    [Fact]
    public async Task UpsertMistakeStatAsync_WhenCorrect_DecrementsAndRemovesStatWhenZero()
    {
        var (connection, db, user, _, firstPair, secondPair) = await CreateSeededContextAsync();
        await using var _conn = connection;
        await using var _db = db;

        // Correct answer when no mistake stat exists should be a no-op
        await LearningStats.UpsertMistakeStatAsync(db, user.Id, secondPair.Id, AnswerOutcome.Correct, CancellationToken.None);
        await db.SaveChangesAsync();
        Assert.Empty(await db.WordMistakeStats.AsNoTracking().ToListAsync());

        // Record 1 wrong + 1 typo
        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Wrong, CancellationToken.None);
        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Typo, CancellationToken.None);
        await db.SaveChangesAsync();

        // First correct answer decrements WrongCount (1 -> 0), keeps TypoCount = 1
        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Correct, CancellationToken.None);
        await db.SaveChangesAsync();

        var afterFirstCorrect = await db.WordMistakeStats.AsNoTracking()
            .SingleAsync(x => x.UserId == user.Id && x.WordPairId == firstPair.Id);
        Assert.Equal(0, afterFirstCorrect.WrongCount);
        Assert.Equal(1, afterFirstCorrect.TypoCount);

        // Second correct answer decrements TypoCount (1 -> 0) and removes the row
        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Correct, CancellationToken.None);
        await db.SaveChangesAsync();

        Assert.Empty(await db.WordMistakeStats.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task ApplyPairs_PreservesExistingWordPairIdsAndMistakeStats_WhileAddingAndRemovingPairs()
    {
        var (connection, db, user, collection, firstPair, secondPair) = await CreateSeededContextAsync();
        await using var _conn = connection;
        await using var _db = db;

        await LearningStats.UpsertMistakeStatAsync(db, user.Id, firstPair.Id, AnswerOutcome.Wrong, CancellationToken.None);
        await LearningStats.UpsertMistakeStatAsync(db, user.Id, secondPair.Id, AnswerOutcome.Typo, CancellationToken.None);
        await db.SaveChangesAsync();

        var loaded = await db.Collections.Include(x => x.WordPairs).SingleAsync(x => x.Id == collection.Id);
        CollectionWordPairUpdater.ApplyPairs(db, loaded,
        [
            new WordPairInput("kotek", "kitty", firstPair.Id),
            new WordPairInput("dom", "house", null)
        ]);
        await db.SaveChangesAsync();

        var pairs = await db.WordPairs.AsNoTracking()
            .Where(x => x.CollectionId == collection.Id)
            .OrderBy(x => x.SortOrder)
            .ToListAsync();

        Assert.Equal(2, pairs.Count);
        Assert.Equal(firstPair.Id, pairs[0].Id);
        Assert.Equal("kotek", pairs[0].SourceText);
        Assert.Equal("kitty", pairs[0].TargetText);
        Assert.Equal(0, pairs[0].SortOrder);

        Assert.NotEqual(secondPair.Id, pairs[1].Id);
        Assert.Equal("dom", pairs[1].SourceText);
        Assert.Equal("house", pairs[1].TargetText);
        Assert.Equal(1, pairs[1].SortOrder);

        var remainingStats = await db.WordMistakeStats.AsNoTracking().ToListAsync();
        var preservedStat = Assert.Single(remainingStats);
        Assert.Equal(firstPair.Id, preservedStat.WordPairId);
        Assert.Equal(1, preservedStat.WrongCount);
    }
}
