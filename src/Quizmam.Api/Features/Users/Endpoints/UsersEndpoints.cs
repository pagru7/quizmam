namespace Quizmam.Api.Features.Users.Endpoints;

public record GetUsersResponseItem(Guid Id, string Name);

public sealed record SelectOrCreateUserRequest(string Name);
public sealed record SelectOrCreateUserResponse(Guid Id, string Name);
