using Forkcast.Domain.Diagnostics;

namespace Forkcast.Domain.Quiz;

public sealed class Belief
{
    private readonly double[] _weights;

    public Belief(IReadOnlyList<Hypothesis> hypotheses, IReadOnlyList<double> weights)
    {
        ArgumentNullException.ThrowIfNull(hypotheses);
        ArgumentNullException.ThrowIfNull(weights);
        ArgumentOutOfRangeException.ThrowIfNotEqual(weights.Count, hypotheses.Count);

        var total = weights.Sum();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(total);

        Hypotheses = hypotheses;
        _weights = [.. weights.Select(w => w / total)];
    }

    public IReadOnlyList<Hypothesis> Hypotheses { get; }

    public IReadOnlyList<double> Weights => _weights;

    public double Entropy() => EntropyOf(_weights);

    public double CoveredMass(int queryCount) => Math.Min(1, CoverQueries(queryCount).Sum(q => q.Mass));

    public double Confidence(int queryCount, double stopMass) =>
        CoverQueries(queryCount).Sum(q => Math.Min(q.Mass, stopMass / queryCount));

    public IReadOnlyList<QueryMass> CoverQueries(int queryCount)
    {
        var covered = new bool[_weights.Length];
        var queries = new List<QueryMass>();

        for (var round = 0; round < queryCount; round++)
        {
            var masses = SumQueryMasses(covered);
            if (masses.Count == 0)
            {
                break;
            }

            var best = masses.MaxBy(m => m.Value);
            queries.Add(new QueryMass(best.Key, best.Value));
            for (var i = 0; i < _weights.Length; i++)
            {
                covered[i] |= Hypotheses[i].QueryKeys.Contains(best.Key);
            }
        }

        return queries;
    }

    public IReadOnlyList<QueryMass> TopQueries(int count) =>
    [
        .. SumQueryMasses(new bool[_weights.Length])
            .OrderByDescending(m => m.Value)
            .Take(count)
            .Select(m => new QueryMass(m.Key, m.Value)),
    ];

    public double Marginal(string questionId, string optionId) =>
        Hypotheses.Index().Where(h => h.Item.Contains(questionId, optionId)).Sum(h => _weights[h.Index]);

    public Hypothesis MostLikely() => Hypotheses[Array.IndexOf(_weights, _weights.Max())];

    public static double EntropyOf(IEnumerable<double> weights)
    {
        var positive = weights.Where(w => w > 0).ToList();
        var total = positive.Sum();

        return positive.Sum(w => -(w / total) * Math.Log2(w / total));
    }

    private Dictionary<string, double> SumQueryMasses(bool[] covered)
    {
        var masses = new Dictionary<string, double>();
        for (var i = 0; i < _weights.Length; i++)
        {
            if (covered[i] || _weights[i] <= 0)
            {
                continue;
            }

            foreach (var key in Hypotheses[i].QueryKeys)
            {
                masses[key] = masses.GetValueOrDefault(key) + _weights[i];
            }
        }

        return masses;
    }
}
