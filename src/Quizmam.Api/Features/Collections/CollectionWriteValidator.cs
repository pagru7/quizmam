using FastEndpoints;
using FluentValidation;

namespace Quizmam.Api.Features.Collections;

public sealed class CollectionWriteValidator 
    : Validator<CollectionWriteRequest>
{
    public CollectionWriteValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SourceLanguageId).NotEmpty();
        RuleFor(x => x.TargetLanguageId).NotEmpty();
        RuleFor(x => x.Pairs).NotNull();
    }
}