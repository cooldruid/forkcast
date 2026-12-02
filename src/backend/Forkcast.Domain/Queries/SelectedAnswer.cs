using Forkcast.Domain.Questions;

namespace Forkcast.Domain.Queries;

internal sealed record SelectedAnswer(Question Question, AnswerOption Option);
