namespace Forkcast.Domain.Selection;

public sealed class CandidateDeduplicator
{
    public IReadOnlyList<Candidate> Deduplicate(IEnumerable<Candidate> candidates, IEnumerable<Uri> seenUrls)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(seenUrls);

        var urls = seenUrls.Select(UrlKey.Create).ToHashSet();
        var titles = new HashSet<string>();
        var unique = new List<Candidate>();

        foreach (var candidate in candidates)
        {
            var url = UrlKey.Create(candidate.Url);
            var title = TextMatcher.Canonicalize(candidate.Title);

            if (urls.Contains(url) || (title.Length > 0 && titles.Contains(title)))
            {
                continue;
            }

            urls.Add(url);
            titles.Add(title);
            unique.Add(candidate);
        }

        return unique;
    }
}
