using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class QuestionPickerTests
{
    private static readonly QuizOptions Options = new()
    {
        MinTerms = 1, ConfidentQueries = 1, StopMass = 0.9, OptionYesNoise = 0, OptionNoNoise = 0,
    };

    private static readonly Question Main = new()
    {
        Id = "main",
        QueryPosition = 1,
        DropOrder = 1,
        Effort = 10,
        Options =
        [
            TestQuiz.Option("a", new() { ["even"] = 1, ["skewed"] = 1, ["shared"] = 1 }),
            TestQuiz.Option("b", new() { ["even"] = 1, ["skewed"] = 0, ["shared"] = 1 }),
            TestQuiz.Option("c", new() { ["even"] = 0, ["skewed"] = 0, ["shared"] = 1 }),
            TestQuiz.Option("d", new() { ["even"] = 0, ["skewed"] = 0, ["shared"] = 1 }),
        ],
    };

    private static TraitQuestion Trait(string trait, string? id = null, double effort = 1) =>
        new() { Id = id ?? trait, Text = $"{trait}?", Trait = trait, Effort = effort };

    private static QuestionPicker CreatePicker(
        IReadOnlyList<TraitQuestion> traitQuestions, IReadOnlyList<Question>? questions = null, QuizOptions? options = null)
    {
        options ??= Options;
        var catalog = new QuestionCatalog { Questions = questions ?? [Main], TraitQuestions = traitQuestions };
        return new QuestionPicker(catalog, TestQuiz.CreateCalculator(options, catalog), options);
    }

    private static Evidence Answered(params (string QuestionId, string Value)[] answers) =>
        new() { Answers = [.. answers.Select(a => new QuizAnswer(a.QuestionId, a.Value))] };

    [Fact]
    public void Next_TraitsWithDifferentSplits_PicksTheEvenSplit()
    {
        // Arrange
        var picker = CreatePicker([Trait("skewed"), Trait("even")]);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal(new AskedQuestion("even", "even?"), step.Question);
    }

    [Fact]
    public void Next_TraitEveryOptionShares_IsNeverPicked()
    {
        // Arrange
        var picker = CreatePicker([Trait("shared")]);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("main:a", step.Question?.Id);
    }

    [Fact]
    public void Next_EqualGainButHigherEffort_PicksTheCheaperQuestion()
    {
        // Arrange
        var picker = CreatePicker([Trait("even", "costly", effort: 2), Trait("even", "cheap")]);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("cheap", step.Question?.Id);
    }

    [Fact]
    public void Next_EqualScores_PicksTheFirstInConfigOrder()
    {
        // Arrange
        var picker = CreatePicker([Trait("even", "first"), Trait("even", "second")]);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("first", step.Question?.Id);
    }

    [Fact]
    public void Next_MaxQuestionsAnswered_ReturnsDone()
    {
        // Arrange
        var picker = CreatePicker([Trait("even"), Trait("skewed")], options: Options with { MaxQuestions = 1 });
        var evidence = Answered(("even", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Null(step.Question);
        Assert.Equal(1, step.Progress);
    }

    [Fact]
    public void Next_StopMassReached_ReturnsDone()
    {
        // Arrange
        var picker = CreatePicker([Trait("even"), Trait("skewed")]);
        var evidence = Answered(("main:a", AnswerValues.Yes));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Null(step.Question);
        Assert.Equal(1, step.Progress);
    }

    [Fact]
    public void Next_NoAnswers_ReportsProgressFromCoveredMass()
    {
        // Arrange
        var picker = CreatePicker([Trait("even")]);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal(0.25 / 0.9, step.Progress, 9);
    }

    [Fact]
    public void Next_TwoConfidentQueriesCoverStopMass_ReturnsDone()
    {
        // Arrange
        var picker = CreatePicker([Trait("even")], options: Options with { ConfidentQueries = 2 });
        var evidence = Answered(("main:c", AnswerValues.No), ("main:d", AnswerValues.No));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Null(step.Question);
        Assert.Equal(1, step.Progress);
    }

    [Fact]
    public void Next_OneConfidentQueryOfTwoNeeded_KeepsAsking()
    {
        // Arrange
        var picker = CreatePicker([Trait("even")]);
        var evidence = Answered(("main:c", AnswerValues.No), ("main:d", AnswerValues.No));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.NotNull(step.Question);
        Assert.Equal(0.5 / 0.9, step.Progress, 9);
    }

    [Fact]
    public void Next_AnsweredQuestion_IsNotAskedAgain()
    {
        // Arrange
        var picker = CreatePicker([Trait("even")]);
        var evidence = Answered(("even", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("main:a", step.Question?.Id);
    }

    [Fact]
    public void Next_OptionQuestions_PicksTheMostEvenlySplitOption()
    {
        // Arrange
        var main = Main with
        {
            Effort = 1,
            Options = [TestQuiz.Option("a"), TestQuiz.Option("b"), TestQuiz.Option("c") with { Prior = 2 }],
        };
        var picker = CreatePicker([], [main], Options with { OptionYesNoise = 0.2, OptionNoNoise = 0.05 });

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("main:c", step.Question?.Id);
    }

    [Fact]
    public void Next_OptionAnsweredYes_AsksAboutAnotherDimension()
    {
        // Arrange
        var side = new Question
        {
            Id = "side",
            QueryPosition = 2,
            DropOrder = 2,
            Effort = 10,
            Options = [TestQuiz.Option("x"), TestQuiz.Option("y")],
        };
        var picker = CreatePicker([], [Main with { Effort = 1 }, side], Options with { MinTerms = 2 });
        var evidence = Answered(("main:a", AnswerValues.Yes));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("side:x", step.Question?.Id);
    }

    [Theory]
    [InlineData(1, "main:b")]
    [InlineData(2, "side:x")]
    public void Next_EqualScoresAfterAnswerInSameDimension_PrefersAnotherDimensionWhenRepeatsCostMore(
        double repeatEffort, string expected)
    {
        // Arrange
        var main = Main with { Effort = 1, Options = [TestQuiz.Option("a"), TestQuiz.Option("b")] };
        var side = main with { Id = "side", Options = [TestQuiz.Option("x"), TestQuiz.Option("y")] };
        var picker = CreatePicker([], [main, side], Options with { RepeatEffort = repeatEffort });
        var evidence = Answered(("main:a", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal(expected, step.Question?.Id);
    }

    [Theory]
    [InlineData(1, "even")]
    [InlineData(6, "main:a")]
    public void Next_TopicAtMaxQuestionsPerTopic_AsksAnotherTopic(int maxPerTopic, string expected)
    {
        // Arrange
        var picker = CreatePicker(
            [Trait("even", effort: 10)], [Main with { Effort = 1 }], Options with { MaxQuestionsPerTopic = maxPerTopic });
        var evidence = Answered(("main:d", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal(expected, step.Question?.Id);
    }

    [Theory]
    [InlineData(false, "time:quick")]
    [InlineData(true, null)]
    public void Next_ConfidentWithAlwaysAskQuestion_AsksItOnce(bool timeAnswered, string? expected)
    {
        // Arrange
        var time = new Question
        {
            Id = "time",
            QueryPosition = 2,
            DropOrder = 2,
            Effort = 10,
            AlwaysAsk = true,
            Options = [TestQuiz.Option("quick") with { MaxMinutes = 30 }],
        };
        var picker = CreatePicker([], [Main, time]);
        (string, string)[] answers = timeAnswered
            ? [("main:a", AnswerValues.Yes), ("time:quick", AnswerValues.DontKnow)]
            : [("main:a", AnswerValues.Yes)];

        // Act
        var step = picker.Next(Answered(answers));

        // Assert
        Assert.Equal(expected, step.Question?.Id);
    }

    [Fact]
    public void Next_OptionWithText_AsksWithThatText()
    {
        // Arrange
        var quick = new AnswerOption { Id = "quick", Label = "Quick", Text = "In a hurry?", Terms = ["quick"], MaxMinutes = 30 };
        var time = new Question { Id = "time", QueryPosition = 2, DropOrder = 2, AnyPrior = 1, Options = [quick] };
        var picker = CreatePicker([], [Main, time]);
        var evidence = Answered(
            ("main:a", AnswerValues.DontKnow),
            ("main:b", AnswerValues.DontKnow),
            ("main:c", AnswerValues.DontKnow),
            ("main:d", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal(new AskedQuestion("time:quick", "In a hurry?"), step.Question);
    }

    [Fact]
    public void Next_FilterQuestionWithMoreGain_LosesToQuestionThatBuildsAQuery()
    {
        // Arrange
        var quick = new AnswerOption { Id = "quick", Label = "Quick", Terms = ["quick"], MaxMinutes = 30 };
        var time = new Question { Id = "time", QueryPosition = 2, DropOrder = 2, AnyPrior = 1, Options = [quick] };
        var picker = CreatePicker([], [Main with { Effort = 1 }, time]);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("main:a", step.Question?.Id);
    }

    [Fact]
    public void Next_QuestionAsked_TracesItFirstWithoutStopReason()
    {
        // Arrange
        var picker = CreatePicker([Trait("even"), Trait("shared")]);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Null(step.Trace!.StopReason);
        Assert.Equal(step.Question!.Id, step.Trace.Questions[0].Id);
        Assert.False(step.Trace.Questions.Single(q => q.Id == "shared").IsEligible);
    }

    [Theory]
    [InlineData("main:a", AnswerValues.Yes, 10, StopReasons.Confident)]
    [InlineData("even", AnswerValues.DontKnow, 1, StopReasons.MaxQuestions)]
    public void Next_Done_TracesTheStopReason(string questionId, string value, int maxQuestions, string expected)
    {
        // Arrange
        var picker = CreatePicker([Trait("even")], options: Options with { MaxQuestions = maxQuestions });
        var evidence = Answered((questionId, value));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal(expected, step.Trace!.StopReason);
    }

    [Fact]
    public void Next_OnlyUninformativeQuestionsLeft_TracesNoInformativeQuestion()
    {
        // Arrange
        var picker = CreatePicker([Trait("shared")], options: Options with { StopMass = 1 });
        var evidence = Answered(
            ("main:a", AnswerValues.DontKnow),
            ("main:b", AnswerValues.DontKnow),
            ("main:c", AnswerValues.DontKnow),
            ("main:d", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Null(step.Question);
        Assert.Equal(StopReasons.NoInformativeQuestion, step.Trace!.StopReason);
    }
}
