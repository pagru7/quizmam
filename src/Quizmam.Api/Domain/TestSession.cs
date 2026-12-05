namespace Quizmam.Api.Domain;

public sealed class TestSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid CollectionId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAt { get; set; }
    public int TotalQuestions { get; set; }
    public int CorrectCount { get; set; }
    public int TypoCount { get; set; }
    public int WrongCount { get; set; }
    public double ScorePercent { get; set; }
    public User User { get; set; } = null!;
    public Collection Collection { get; set; } = null!;
    public ICollection<TestAnswer> Answers { get; set; } = new List<TestAnswer>();
}
