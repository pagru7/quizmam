namespace Quizmam.Api.Domain;

public sealed class Language
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public ICollection<Collection> SourceCollections { get; set; } = new List<Collection>();
    public ICollection<Collection> TargetCollections { get; set; } = new List<Collection>();
}