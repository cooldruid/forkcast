namespace Forkcast.Domain;

public interface IRecipeSource
{
    Task<IReadOnlyList<Candidate>> SearchAsync(
        IReadOnlyList<string> queries,
        IReadOnlyCollection<Uri> excludedUrls,
        CancellationToken cancellationToken = default);
}
