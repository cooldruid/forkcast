using Forkcast.Domain.Queries;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Selection;

namespace Forkcast.Domain.Batches;

public sealed class BatchService(
    AnswerResolver resolver,
    QueryBuilder queryBuilder,
    IRecipeSource source,
    CandidateSelector selector,
    SelectionOptions options)
{
    public async Task<Batch> FindAsync(
        Answers answers, IReadOnlyCollection<Uri> seenUrls, CancellationToken cancellationToken = default)
    {
        var resolved = resolver.Resolve(answers);
        var plan = queryBuilder.Build(resolved.Answers);

        var excluded = new List<Uri>(seenUrls);
        var found = new List<Candidate>();
        IReadOnlyList<Candidate> selected = [];

        foreach (var queries in plan.Fallbacks.Select(f => (IReadOnlyList<string>)[f]).Prepend(plan.Variants))
        {
            var candidates = await source.SearchAsync(queries, excluded, cancellationToken);
            found.AddRange(candidates);
            excluded.AddRange(candidates.Select(c => c.Url));

            selected = selector.Select(found, resolved.Answers, seenUrls);
            if (selected.Count >= options.MinResults)
            {
                break;
            }
        }

        return new Batch { Candidates = selected, RandomPicks = resolved.RandomPicks };
    }
}
