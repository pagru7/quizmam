namespace Quizmam.Api.Features.Learning;

public sealed record EvaluateAnswerRequest(Guid WordPairId, string Direction, string EnteredText);
public sealed record EvaluateAnswerResponse(Guid WordPairId, string ExpectedText, string EnteredText, string Outcome);

public sealed record TestAnswerSubmission(Guid WordPairId, string PromptDirection, string EnteredText);
public sealed record SubmitTestRequest(Guid CollectionId, List<TestAnswerSubmission> Answers);
public sealed record SubmitTestAnswerResponse(Guid WordPairId, string ExpectedText, string EnteredText, string Outcome);
public sealed record SubmitTestResponse(Guid SessionId, int TotalQuestions, int CorrectCount, int TypoCount, int WrongCount, double ScorePercent, List<SubmitTestAnswerResponse> Answers);

public sealed record ProblematicWordResponse(
    Guid WordPairId,
    Guid CollectionId,
    string CollectionName,
    string SourceLanguage,
    string TargetLanguage,
    string SourceText,
    string TargetText,
    int TypoCount,
    int WrongCount,
    int Score);