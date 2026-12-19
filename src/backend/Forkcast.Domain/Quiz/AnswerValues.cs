namespace Forkcast.Domain.Quiz;

public static class AnswerValues
{
    public const string Yes = "yes";
    public const string No = "no";
    public const string DontCare = "dontCare";

    public static bool IsReserved(string value) => value is Yes or No or DontCare;
}
