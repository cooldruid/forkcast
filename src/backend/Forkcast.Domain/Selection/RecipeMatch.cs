using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Selection;

public sealed record RecipeMatch(DimensionBelief Dimension, AnswerOption Option, double Strength, bool FromIngredients);
