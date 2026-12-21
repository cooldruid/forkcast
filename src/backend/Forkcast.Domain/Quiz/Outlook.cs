namespace Forkcast.Domain.Quiz;

internal sealed record Outlook(double Entropy, double Confidence, int ConfidentQueries, double StopMass);
