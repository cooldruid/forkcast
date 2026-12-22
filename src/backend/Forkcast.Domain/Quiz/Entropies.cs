namespace Forkcast.Domain.Quiz;

internal static class Entropies
{
    public static double Of(IEnumerable<double> weights)
    {
        var positive = weights.Where(w => w > 0).ToList();
        var total = positive.Sum();

        return positive.Sum(w => -(w / total) * Math.Log2(w / total));
    }
}
