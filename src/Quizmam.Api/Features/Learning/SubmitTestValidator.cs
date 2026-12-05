using FastEndpoints;
using FluentValidation;

namespace Quizmam.Api.Features.Learning;

public sealed class SubmitTestValidator 
    : Validator<SubmitTestRequest>
{
    public SubmitTestValidator()
    {
        RuleFor(x => x.CollectionId).NotEmpty();
        RuleFor(x => x.Answers).NotNull().NotEmpty();
    }
}