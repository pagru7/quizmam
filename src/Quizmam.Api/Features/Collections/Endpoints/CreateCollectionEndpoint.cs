using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Domain;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Collections.Endpoints;

public sealed class CreateCollectionEndpoint(AppDbContext dbContext) 
    : Endpoint<CollectionWriteRequest, CollectionDetailsResponse>
{
    public override void Configure()
    {
        Post("/api/collections");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CollectionWriteRequest req, CancellationToken ct)
    {
        var currentUserId = CurrentUserCookie.Read(HttpContext.Request);
        if (currentUserId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var cleanPairs = req.Pairs
            .Select(x =>
                new WordPairInput(
                    (x.SourceText ?? string.Empty).Trim(),
                    (x.TargetText ?? string.Empty).Trim(), x.Id))
            .Where(x => x.SourceText.Length > 0 && x.TargetText.Length > 0)
            .ToList();

        if (cleanPairs.Count < 2)
        {
            AddError("At least two complete word pairs are required.");
            await Send.ErrorsAsync(400, ct);
            return;
        }

        var collection = new Collection
        {
            Name = req.Name.Trim(),
            OwnerId = currentUserId.Value,
            SourceLanguageId = req.SourceLanguageId,
            TargetLanguageId = req.TargetLanguageId,
            UpdatedAt = DateTime.UtcNow
        };

        dbContext.Collections.Add(collection);
        for (var i = 0; i < cleanPairs.Count; i++)
        {
            dbContext.WordPairs.Add(new WordPair
            {
                Collection = collection,
                SourceText = cleanPairs[i].SourceText,
                TargetText = cleanPairs[i].TargetText,
                SortOrder = i
            });
        }

        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            AddError("Collection name must be unique per owner.");
            await Send.ErrorsAsync(409, ct);
            return;
        }

        var created = await CollectionMapper.LoadCollectionAsync(dbContext, collection.Id, ct);
        await Send.CreatedAtAsync<GetCollectionDetailsEndpoint>(new { id = collection.Id }, created, cancellation: ct);
    }
}