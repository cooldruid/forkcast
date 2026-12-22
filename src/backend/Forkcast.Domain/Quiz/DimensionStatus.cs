using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed record DimensionStatus(
    Question Dimension,
    int QuestionsAsked,
    double ShortlistMass,
    bool IsRelevance,
    bool IsSettled,
    IReadOnlyList<OptionQuestion> AskableOptions);
