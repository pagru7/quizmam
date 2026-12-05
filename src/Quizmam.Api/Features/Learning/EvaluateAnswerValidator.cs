using FastEndpoints;
using FluentValidation;

namespace Quizmam.Api.Features.Learning;

public sealed class EvaluateAnswerValidator 
    : Validator<EvaluateAnswerRequest>
{
    public EvaluateAnswerValidator()
    {
        RuleFor(x => x.WordPairId).NotEmpty();
        RuleFor(x => x.Direction).NotEmpty();
        RuleFor(x => x.EnteredText).NotNull();
    }
}