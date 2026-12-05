using FastEndpoints;
using FluentValidation;
using Quizmam.Api.Features.Users.Endpoints;

namespace Quizmam.Api.Features.Users;

public sealed class SelectOrCreateUserValidator : Validator<SelectOrCreateUserRequest>
{
    public SelectOrCreateUserValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
    }
}
