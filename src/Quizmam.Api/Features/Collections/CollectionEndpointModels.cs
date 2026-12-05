namespace Quizmam.Api.Features.Collections;

public sealed record WordPairInput(string SourceText, string TargetText, Guid? Id = null);
public sealed record CollectionWriteRequest(string Name, Guid SourceLanguageId, Guid TargetLanguageId, List<WordPairInput> Pairs);
public sealed record CollectionSummaryResponse(Guid Id, string Name, string OwnerName, string SourceLanguage, string TargetLanguage, int PairCount, int TestCount, double AverageScore);
public sealed record CollectionDetailsResponse(
    Guid Id,
    string Name,
    Guid OwnerId,
    string OwnerName,
    Guid SourceLanguageId,
    string SourceLanguage,
    Guid TargetLanguageId,
    string TargetLanguage,
    List<WordPairResponse> Pairs);
public sealed record WordPairResponse(Guid Id, string SourceText, string TargetText, int SortOrder);
public sealed record CollectionStatsResponse(int TestsTaken, int CorrectCount, int TypoCount, int WrongCount, double AverageScore);

public sealed record UpdateCollectionRequest(Guid Id, string Name, Guid SourceLanguageId, Guid TargetLanguageId, List<WordPairInput> Pairs);