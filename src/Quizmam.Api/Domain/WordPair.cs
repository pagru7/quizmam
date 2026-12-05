namespace Quizmam.Api.Domain;

public sealed class WordPair
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CollectionId { get; set; }
    public required string SourceText { get; set; }
    public required string TargetText { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Collection Collection { get; set; } = null!;
    public ICollection<TestAnswer> TestAnswers { get; set; } = new List<TestAnswer>();
    public ICollection<WordMistakeStat> MistakeStats { get; set; } = new List<WordMistakeStat>();
}