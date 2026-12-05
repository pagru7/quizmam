namespace Quizmam.Api.Domain;

public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Collection> Collections { get; set; } = new List<Collection>();
    public ICollection<TestSession> TestSessions { get; set; } = new List<TestSession>();
    public ICollection<WordMistakeStat> MistakeStats { get; set; } = new List<WordMistakeStat>();
}
