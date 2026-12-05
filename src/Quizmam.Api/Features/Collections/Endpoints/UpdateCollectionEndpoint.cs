using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Quizmam.Api.Common;
using Quizmam.Api.Infrastructure;

namespace Quizmam.Api.Features.Collections.Endpoints;

public sealed class UpdateCollectionEndpoint(AppDbContext dbContext) 
    : Endpoint<UpdateCollectionRequest, CollectionDetailsResponse>
{
    public override void Configure()
    {
        Put("/api/collections/{id:guid}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(UpdateCollectionRequest req, CancellationToken ct)
    {
        var currentUserId = CurrentUserCookie.Read(HttpContext.Request);
        if (currentUserId is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        if (Route<Guid>("id") != req.Id)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var collection = await dbContext.Collections.Include(x => x.WordPairs)
            .FirstOrDefaultAsync(x => x.Id == req.Id, ct);
        if (collection is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        if (collection.OwnerId != currentUserId.Value)
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var cleanPairs = req.Pairs
            .Select(x => new WordPairInput((x.SourceText ?? string.Empty).Trim(), (x.TargetText ?? string.Empty).Trim(), x.Id))
            .Where(x => x.SourceText.Length > 0 && x.TargetText.Length > 0)
            .ToList();

        if (cleanPairs.Count < 2)
        {
            AddError("At least two complete word pairs are required.");
            await Send.ErrorsAsync(400, ct);
            return;
        }

        collection.Name = req.Name.Trim();
        collection.SourceLanguageId = req.SourceLanguageId;
        collection.TargetLanguageId = req.TargetLanguageId;
        collection.UpdatedAt = DateTime.UtcNow;

        CollectionWordPairUpdater.ApplyPairs(dbContext, collection, cleanPairs);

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

        var updated = await CollectionMapper.LoadCollectionAsync(dbContext, collection.Id, ct);
        if (updated is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        await Send.OkAsync(updated, ct);
    }
}