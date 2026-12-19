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

    public double TopMass(int count) => _weights.OrderDescending().Take(count).Sum();

    public double Marginal(string questionId, string optionId) =>
        Hypotheses.Index().Where(h => h.Item.Contains(questionId, optionId)).Sum(h => _weights[h.Index]);

    public Hypothesis MostLikely() => Hypotheses[Array.IndexOf(_weights, _weights.Max())];

    public static double EntropyOf(IEnumerable<double> weights)
    {
        var positive = weights.Where(w => w > 0).ToList();
        var total = positive.Sum();

        return positive.Sum(w => -(w / total) * Math.Log2(w / total));
    }
}
