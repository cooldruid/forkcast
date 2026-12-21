using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Queries;

public sealed record PlannedQuery(
    string Text, Answers Answers, IReadOnlyDictionary<string, AnswerOption> Selections, double Weight);
