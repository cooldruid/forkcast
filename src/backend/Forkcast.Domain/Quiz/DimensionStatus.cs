using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed record DimensionStatus(
    Question Dimension,
    int QuestionsAsked,
    bool HasYes,
    int QuestionsAskedAfterYes,
    double ShortlistMass,
    bool IsRelevance,
    bool IsSettled,
    IReadOnlyList<OptionQuestion> AskableOptions,
    IReadOnlyList<GroupQuestion> AskableGroups,
    GroupQuestion? PendingTiles)
{
    public int AskableCount => AskableOptions.Count + AskableGroups.Count;
}
