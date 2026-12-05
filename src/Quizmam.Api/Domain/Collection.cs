namespace Quizmam.Api.Domain;

public sealed class Collection
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public Guid OwnerId { get; set; }
    public Guid SourceLanguageId { get; set; }
    public Guid TargetLanguageId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public User Owner { get; set; } = null!;
    public Language SourceLanguage { get; set; } = null!;
    public Language TargetLanguage { get; set; } = null!;
    public ICollection<WordPair> WordPairs { get; set; } = new List<WordPair>();
    public ICollection<TestSession> TestSessions { get; set; } = new List<TestSession>();
}
