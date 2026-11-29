namespace Forkcast.Domain;

public interface IRecipeSource
{
    Task<IReadOnlyList<Candidate>> SearchAsync(string query, CancellationToken cancellationToken = default);
}
