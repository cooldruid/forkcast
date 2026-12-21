namespace Forkcast.Domain.Selection;

public sealed class CandidateSelector(
    CandidateValidator validator,
    CandidateRanker ranker,
    CandidateDeduplicator deduplicator,
    SelectionOptions options)
{
    public IReadOnlyList<Candidate> Select(
        IEnumerable<Candidate> candidates,
        IReadOnlyDictionary<string, Answers> answersByQuery,
        Answers defaultAnswers,
        IEnumerable<Uri> seenUrls,
        IReadOnlyList<string>? queryOrder = null)
    {
        var valid = candidates.Where(c => validator.IsValid(c, GetAnswers(c, answersByQuery, defaultAnswers)));
        var ranked = ranker.Rank(valid, defaultAnswers, queryOrder);

        return deduplicator.Deduplicate(ranked, seenUrls).Take(options.BatchSize).ToList();
    }

    public string? GetRejection(
        Candidate candidate, IReadOnlyDictionary<string, Answers> answersByQuery, Answers defaultAnswers) =>
        validator.GetRejection(candidate, GetAnswers(candidate, answersByQuery, defaultAnswers));

    private static Answers GetAnswers(
        Candidate candidate, IReadOnlyDictionary<string, Answers> answersByQuery, Answers defaultAnswers) =>
        candidate.Query is { } query && answersByQuery.TryGetValue(query, out var answers) ? answers : defaultAnswers;
}
