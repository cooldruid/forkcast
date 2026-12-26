using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Quiz;

public sealed class DimensionBelief
{
    private readonly double[] _weights;
    private readonly double[] _baseWeights;

    public DimensionBelief(
        Question question,
        IReadOnlyList<AnswerOption?> values,
        IReadOnlyList<double> weights,
        IReadOnlyList<double> baseWeights)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(weights);
        ArgumentNullException.ThrowIfNull(baseWeights);
        ArgumentOutOfRangeException.ThrowIfNotEqual(weights.Count, values.Count);
        ArgumentOutOfRangeException.ThrowIfNotEqual(baseWeights.Count, values.Count);

        Question = question;
        Values = values;
        _weights = Normalize(weights);
        _baseWeights = Normalize(baseWeights);
    }

    public Question Question { get; }

    public IReadOnlyList<AnswerOption?> Values { get; }

    public IReadOnlyList<double> Weights => _weights;

    public IReadOnlyList<double> BaseWeights => _baseWeights;

    public double AnyProbability => Values.Index().Where(v => v.Item is null).Sum(v => _weights[v.Index]);

    public double Entropy() => Entropies.Of(_weights);

    public double Certainty()
    {
        if (Values.Count <= 1)
        {
            return 1;
        }

        var certainty = 1 - Entropy() / Math.Log2(Values.Count);

        return certainty < 1e-9 ? 0 : certainty;
    }

    public double Probability(string optionId)
    {
        var index = IndexOf(optionId);

        return index < 0 ? 0 : _weights[index];
    }

    public double ShortlistMass(int count) => _weights.OrderDescending().Take(count).Sum();

    public IReadOnlyList<AnswerOption?> Shortlist(int count, Random random, IReadOnlySet<string>? preferred = null)
    {
        ArgumentNullException.ThrowIfNull(random);

        var order = Enumerable.Range(0, Values.Count).ToArray();
        random.Shuffle(order);

        return [.. order
            .Where(i => _weights[i] > 0)
            .OrderByDescending(i => Values[i] is { } option && preferred?.Contains(option.Id) == true)
            .ThenByDescending(i => _weights[i])
            .Take(count)
            .Select(i => Values[i])];
    }

    private int IndexOf(string optionId)
    {
        for (var i = 0; i < Values.Count; i++)
        {
            if (Values[i]?.Id == optionId)
            {
                return i;
            }
        }

        return -1;
    }

    private static double[] Normalize(IReadOnlyList<double> weights)
    {
        var total = weights.Sum();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(total);

        return [.. weights.Select(w => w / total)];
    }
}
