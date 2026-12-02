namespace Forkcast.Domain.Selection;

public sealed class CandidateSelector(
    CandidateValidator validator,
    CandidateRanker ranker,
    CandidateDeduplicator deduplicator,
    SelectionOptions options)
{
    public IReadOnlyList<Candidate> Select(
        IEnumerable<Candidate> candidates, Answers answers, IEnumerable<Uri> seenUrls)
    {
        var valid = candidates.Where(c => validator.IsValid(c, answers));
        var ranked = ranker.Rank(valid, answers);

        return deduplicator.Deduplicate(ranked, seenUrls).Take(options.BatchSize).ToList();
    }
}
