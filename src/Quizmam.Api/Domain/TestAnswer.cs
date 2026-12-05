namespace Quizmam.Api.Domain;

public sealed class TestAnswer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public Guid WordPairId { get; set; }
    public required string PromptDirection { get; set; }
    public required string ExpectedText { get; set; }
    public required string EnteredText { get; set; }
    public required string Outcome { get; set; }
    public TestSession Session { get; set; } = null!;
    public WordPair WordPair { get; set; } = null!;
}
