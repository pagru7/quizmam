using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Collections;

internal static class CollectionMapper
{
    public static async Task<CollectionDetailsResponse?> LoadCollectionAsync(AppDbContext dbContext, Guid id, CancellationToken ct)
    {
        return await dbContext.Collections
            .Where(x => x.Id == id)
            .Select(x => new CollectionDetailsResponse(
                x.Id,
                x.Name,
                x.OwnerId,
                x.Owner.Name,
                x.SourceLanguageId,
                x.SourceLanguage.Name,
                x.TargetLanguageId,
                x.TargetLanguage.Name,
                x.WordPairs.OrderBy(p => p.SortOrder).Select(p => new WordPairResponse(p.Id, p.SourceText, p.TargetText, p.SortOrder)).ToList()))
            .FirstOrDefaultAsync(ct);
    }
}