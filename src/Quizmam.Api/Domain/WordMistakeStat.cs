namespace Quizmam.Api.Domain;

public sealed class WordMistakeStat
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid WordPairId { get; set; }
    public int TypoCount { get; set; }
    public int WrongCount { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public User User { get; set; } = null!;
    public WordPair WordPair { get; set; } = null!;
}