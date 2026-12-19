using Forkcast.Domain.Quiz;

namespace Forkcast.Api.Quiz;

public sealed record AskedQuestionResponse(string Id, string Text)
{
    public static AskedQuestionResponse From(AskedQuestion question) => new(question.Id, question.Text);
}
