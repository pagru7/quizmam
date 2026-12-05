using FluentValidation;
using Quizmam.Api.Domain;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Collections;

public static class CollectionWordPairUpdater
{
    public static void ApplyPairs(AppDbContext dbContext, Collection collection, IReadOnlyList<WordPairInput> cleanPairs)
    {
        // Snapshot existing pairs before adding new rows so EF Core relationship fixup
        // does not cause newly added WordPairs to be included in the removal list.
        var existingById = collection.WordPairs.ToDictionary(x => x.Id);
        var retainedIds = new HashSet<Guid>();

        for (var i = 0; i < cleanPairs.Count; i++)
        {
            var input = cleanPairs[i];
            if (input.Id.HasValue && existingById.TryGetValue(input.Id.Value, out var existing) && retainedIds.Add(existing.Id))
            {
                existing.SourceText = input.SourceText;
                existing.TargetText = input.TargetText;
                existing.SortOrder = i;
            }
            else
            {
                dbContext.WordPairs.Add(new WordPair
                {
                    CollectionId = collection.Id,
                    SourceText = input.SourceText,
                    TargetText = input.TargetText,
                    SortOrder = i
                });
            }
        }

        var toRemove = existingById.Values.Where(x => !retainedIds.Contains(x.Id)).ToList();
        if (toRemove.Count > 0)
        {
            dbContext.WordPairs.RemoveRange(toRemove);
        }
    }
}