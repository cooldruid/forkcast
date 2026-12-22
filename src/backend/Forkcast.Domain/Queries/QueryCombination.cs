using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Queries;

internal sealed record QueryCombination(
    IReadOnlyDictionary<string, AnswerOption> Selections,
    int Terms,
    double Score,
    double TieBreak,
    double SamplingKey);
