using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class TasteCalculatorTests
{
    private readonly TasteCalculator _calculator = TestQuiz.CreateTasteCalculator();

    private static Evidence Answered(string questionId, string value) =>
        new() { Answers = [new QuizAnswer(questionId, value)] };

    private static double[] Normalized(params double[] weights) => [.. weights.Select(w => w / weights.Sum())];

    private static void AssertWeights(double[] expected, IReadOnlyList<double> actual) =>
        Assert.Equal(expected, actual, (a, b) => Math.Abs(a - b) < 1e-9);

    [Fact]
    public void Calculate_NoEvidence_ReturnsNormalizedPriorsPerDimension()
    {
        // Arrange
        var evidence = new Evidence();

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        Assert.Equal(3, belief.Dimensions.Count);
        AssertWeights(Normalized(1, 1, 1), belief["format"].Weights);
        AssertWeights(Normalized(1, 1, 1), belief["main"].Weights);
        AssertWeights(Normalized(1, 4), belief["time"].Weights);
    }

    [Fact]
    public void Calculate_NoDiet_KeepsOptionsNotForADiet()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                new Question
                {
                    Id = "main",
                    QueryPosition = 1,
                    DropOrder = 1,
                    Options = [TestQuiz.Option("chicken") with { NotFor = ["vegan"] }, TestQuiz.Option("tofu")],
                },
            ],
        };
        var calculator = new TasteCalculator(catalog, new QuizOptions());

        // Act
        var belief = calculator.Calculate(new Evidence());

        // Assert
        AssertWeights(Normalized(1, 1), belief["main"].Weights);
    }

    [Fact]
    public void Calculate_TraitYes_UsesEachOptionsOwnTraitValue()
    {
        // Arrange
        var evidence = Answered("warm", AnswerValues.Yes);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(0.82, 0.18, 0.5), belief["format"].Weights);
    }

    [Fact]
    public void Calculate_TraitNo_InvertsEachOptionsOwnTraitValue()
    {
        // Arrange
        var evidence = Answered("warm", AnswerValues.No);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(0.18, 0.82, 0.5), belief["format"].Weights);
    }

    [Fact]
    public void Calculate_TraitUndefinedForOptionAndAny_UsesNeutralHalf()
    {
        // Arrange
        var evidence = Answered("warm", AnswerValues.Yes);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(0.66, 0.5, 0.5), belief["main"].Weights);
    }

    [Fact]
    public void Calculate_TraitAnswer_KeepsBaseWeightsWithoutTrait()
    {
        // Arrange
        var evidence = Answered("warm", AnswerValues.Yes);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(1, 1, 1), belief["format"].BaseWeights);
    }

    [Fact]
    public void Calculate_OptionYes_RaisesOnlyThatOption()
    {
        // Arrange
        var evidence = Answered("format:soup", AnswerValues.Yes);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(3, 1, 1), belief["format"].Weights);
    }

    [Fact]
    public void Calculate_OptionYesFromFlatStartWithEightOptionsAndAny_GivesThreeElevenths()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                new Question
                {
                    Id = "main",
                    QueryPosition = 0,
                    DropOrder = 0,
                    AnyPrior = 1,
                    Options = [.. Enumerable.Range(1, 8).Select(i => TestQuiz.Option($"option{i}"))],
                },
            ],
        };
        var calculator = TestQuiz.CreateTasteCalculator(catalog: catalog);
        var evidence = Answered("main:option1", AnswerValues.Yes);

        // Act
        var belief = calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(3, 1, 1, 1, 1, 1, 1, 1, 1), belief["main"].Weights);
    }

    [Fact]
    public void Calculate_TwoOptionYeses_LeavesThoseOptionsEqual()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers = [new QuizAnswer("main:lentils", AnswerValues.Yes), new QuizAnswer("main:tofu", AnswerValues.Yes)],
        };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(3, 3, 1), belief["main"].Weights);
    }

    [Fact]
    public void Calculate_OptionNo_ZeroesThatOption()
    {
        // Arrange
        var evidence = Answered("format:soup", AnswerValues.No);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(0, 1, 1), belief["format"].Weights);
    }

    [Fact]
    public void Calculate_TimeYes_IsStrict()
    {
        // Arrange
        var evidence = Answered("time:quick", AnswerValues.Yes);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights([1, 0], belief["time"].Weights);
    }

    [Fact]
    public void Calculate_TimeNo_IsStrict()
    {
        // Arrange
        var calculator = TestQuiz.CreateTasteCalculator(new QuizOptions { OptionNoNoise = 0.3 });
        var evidence = Answered("time:quick", AnswerValues.No);

        // Act
        var belief = calculator.Calculate(evidence);

        // Assert
        AssertWeights([0, 1], belief["time"].Weights);
    }

    [Fact]
    public void Calculate_AvoidedIngredient_ZeroesMatchingOptions()
    {
        // Arrange
        var evidence = new Evidence { NegativeIngredients = ["tofu"] };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(1, 0, 1), belief["main"].Weights);
        AssertWeights(Normalized(1, 1, 1), belief["format"].Weights);
    }

    [Fact]
    public void Calculate_AvoidedIngredientInOtherFormAndCase_ZeroesMatchingOptions()
    {
        // Arrange
        var evidence = new Evidence { NegativeIngredients = ["Lentil"] };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(0, 1, 1), belief["main"].Weights);
    }

    [Theory]
    [InlineData("fish")]
    [InlineData("Fishes")]
    public void Calculate_AvoidedKind_ZeroesCoveredOptions(string typed)
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                new Question
                {
                    Id = "main",
                    QueryPosition = 1,
                    DropOrder = 1,
                    Options = [TestQuiz.Option("salmon"), TestQuiz.Option("lentils")],
                },
            ],
            AlsoAvoided = new Dictionary<string, IReadOnlyList<string>> { ["fish"] = ["salmon"] },
        };
        var calculator = TestQuiz.CreateTasteCalculator(catalog: catalog);
        var evidence = new Evidence { NegativeIngredients = [typed] };

        // Act
        var belief = calculator.Calculate(evidence);

        // Assert
        AssertWeights([0, 1], belief["main"].Weights);
    }

    [Fact]
    public void Calculate_WantedIngredientOfAvoidedKind_BoostsItAndZeroesTheRest()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                new Question
                {
                    Id = "main",
                    QueryPosition = 1,
                    DropOrder = 1,
                    Options = [TestQuiz.Option("salmon"), TestQuiz.Option("tuna"), TestQuiz.Option("lentils")],
                },
            ],
            AlsoAvoided = new Dictionary<string, IReadOnlyList<string>> { ["fish"] = ["salmon", "tuna"] },
        };
        var calculator = TestQuiz.CreateTasteCalculator(catalog: catalog);
        var evidence = new Evidence { PositiveIngredients = ["smoked salmon"], NegativeIngredients = ["fish"] };

        // Act
        var belief = calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(3, 0, 1), belief["main"].Weights);
    }

    [Fact]
    public void Calculate_WantedIngredient_BoostsMatchingOptions()
    {
        // Arrange
        var evidence = new Evidence { PositiveIngredients = ["lentils"] };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(3, 1, 1), belief["main"].Weights);
    }

    [Fact]
    public void Calculate_LikedSwipe_BoostsCardOptions()
    {
        // Arrange
        var evidence = new Evidence
        {
            Feedback = [new SwipeFeedback(new Dictionary<string, string> { ["format"] = "soup", ["main"] = "tofu" }, true)],
        };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(1.5, 1, 1), belief["format"].Weights);
        AssertWeights(Normalized(1, 1.5, 1), belief["main"].Weights);
    }

    [Fact]
    public void Calculate_SkippedSwipe_LowersCardOptions()
    {
        // Arrange
        var evidence = new Evidence
        {
            Feedback = [new SwipeFeedback(new Dictionary<string, string> { ["format"] = "soup" }, false)],
        };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(0.85, 1, 1), belief["format"].Weights);
    }

    [Fact]
    public void Calculate_UnknownIds_AreIgnored()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers =
            [
                new QuizAnswer("nothing", AnswerValues.Yes),
                new QuizAnswer("format:ghost", AnswerValues.No),
                new QuizAnswer("warm", AnswerValues.DontKnow),
            ],
            Feedback = [new SwipeFeedback(new Dictionary<string, string> { ["format"] = "ghost", ["ghost"] = "soup" }, true)],
        };

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights(Normalized(1, 1, 1), belief["format"].Weights);
        AssertWeights(Normalized(1, 1, 1), belief["main"].Weights);
    }

    [Theory]
    [InlineData("format:soup", AnswerValues.DontKnow)]
    [InlineData("time:quick", AnswerValues.DontKnow)]
    [InlineData("main:tofu", "tofu")]
    public void Calculate_OptionAnswerThatIsNotYesOrNo_ChangesNothing(string questionId, string value)
    {
        // Arrange
        var baseline = _calculator.Calculate(new Evidence());
        var evidence = Answered(questionId, value);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        Assert.All(baseline.Dimensions, d => AssertWeights([.. d.Value.Weights], belief[d.Key].Weights));
    }

    [Fact]
    public void Calculate_AnswerInOneDimension_LeavesOthersUnchanged()
    {
        // Arrange
        var baseline = _calculator.Calculate(new Evidence());
        var evidence = Answered("format:soup", AnswerValues.Yes);

        // Act
        var belief = _calculator.Calculate(evidence);

        // Assert
        AssertWeights([.. baseline["main"].Weights], belief["main"].Weights);
        AssertWeights([.. baseline["time"].Weights], belief["time"].Weights);
    }

    [Fact]
    public void Calculate_DimensionWithNoWeightLeft_ThrowsContradictoryAnswers()
    {
        // Arrange
        var evidence = new Evidence
        {
            Answers = [new QuizAnswer("time:quick", AnswerValues.Yes), new QuizAnswer("time:quick", AnswerValues.No)],
        };

        // Act
        var act = () => _calculator.Calculate(evidence);

        // Assert
        Assert.Throws<ContradictoryAnswersException>(act);
    }
}
