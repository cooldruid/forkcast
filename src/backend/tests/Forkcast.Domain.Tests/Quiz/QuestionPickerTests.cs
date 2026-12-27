using Forkcast.Domain.Diagnostics;
using Forkcast.Domain.Questions;
using Forkcast.Domain.Quiz;

namespace Forkcast.Domain.Tests.Quiz;

public class QuestionPickerTests
{
    private static readonly QuizOptions Options = new() { ShortlistSize = 1 };

    private static readonly Question Time = new()
    {
        Id = "time",
        QueryPosition = 0,
        DropOrder = 1,
        AnyPrior = 4,
        AlwaysAsk = true,
        Options = [TestQuiz.Option("quick") with { MaxMinutes = 30 }],
    };

    private static Question Dimension(string id, params string[] options) => new()
    {
        Id = id,
        QueryPosition = 1,
        DropOrder = 1,
        Options =
        [
            .. options.Select((o, i) => TestQuiz.Option(o, new() { ["even"] = i < options.Length / 2 ? 1 : 0, ["shared"] = 1 })),
        ],
    };

    private static QuestionCatalog CreateCatalog(bool withTime = true, int evenTraits = 1) => new()
    {
        Questions =
        [
            Dimension("format", "a", "b", "c", "d"),
            Dimension("cuisine", "x", "y"),
            .. withTime ? new[] { Time } : [],
        ],
        TraitQuestions =
        [
            .. Enumerable.Range(0, evenTraits).Select(i => new TraitQuestion { Id = $"even{i}", Text = "even?", Trait = "even" }),
            new TraitQuestion { Id = "shared", Text = "shared?", Trait = "shared" },
        ],
    };

    [Fact]
    public void Next_VeganSayingNoToEverything_NeverAsksAboutAnOptionNotForVegans()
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
                    AnyPrior = 1,
                    Options =
                    [
                        TestQuiz.Option("chicken") with { NotFor = ["vegan"] },
                        TestQuiz.Option("tofu"),
                        TestQuiz.Option("beans"),
                    ],
                },
            ],
        };
        var picker = new QuestionPicker(
            catalog, new TasteCalculator(catalog, Options), new QuizStatusCalculator(catalog, Options), Options);
        var evidence = new Evidence { Diet = "vegan" };
        var asked = new List<string>();

        // Act
        while (picker.Next(evidence).Question is { } question)
        {
            asked.Add(question.Id);
            evidence = evidence with { Answers = [.. evidence.Answers, new QuizAnswer(question.Id, AnswerValues.No)] };
        }

        // Assert
        Assert.NotEmpty(asked);
        Assert.DoesNotContain("main:chicken", asked);
    }

    private static QuestionCatalog WeightedCatalog() => new()
    {
        Questions =
        [
            new Question
            {
                Id = "main",
                QueryPosition = 1,
                DropOrder = 1,
                Options =
                [
                    TestQuiz.Option("a") with { Prior = 6 },
                    TestQuiz.Option("b") with { Prior = 2.5 },
                    TestQuiz.Option("c") with { Prior = 1 },
                    TestQuiz.Option("d") with { Prior = 0.5 },
                ],
            },
        ],
        TraitQuestions = [],
    };

    private static QuestionCatalog WeakTraitCatalog() => new()
    {
        Questions =
        [
            new Question
            {
                Id = "main",
                QueryPosition = 1,
                DropOrder = 1,
                Options =
                [
                    TestQuiz.Option("a", new() { ["weak"] = 0.55 }),
                    TestQuiz.Option("b", new() { ["weak"] = 0.45 }),
                    TestQuiz.Option("c", new() { ["weak"] = 0.5 }),
                    TestQuiz.Option("d", new() { ["weak"] = 0.5 }),
                ],
            },
        ],
        TraitQuestions = [new TraitQuestion { Id = "weak", Text = "weak?", Trait = "weak" }],
    };

    private static QuestionPicker CreatePicker(QuizOptions? options = null, QuestionCatalog? catalog = null)
    {
        options ??= Options;
        catalog ??= CreateCatalog();
        return new QuestionPicker(
            catalog,
            new TasteCalculator(catalog, options),
            new QuizStatusCalculator(catalog, options),
            options);
    }

    private static Evidence Answered(params (string QuestionId, string Value)[] answers) =>
        new() { Answers = [.. answers.Select(a => new QuizAnswer(a.QuestionId, a.Value))] };

    [Fact]
    public void Next_NoAnswers_AsksTraitBeforeOptions()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("even0", step.Question?.Id);
        Assert.Equal(QuestionKinds.Trait, step.Trace!.QuestionKind);
    }

    [Fact]
    public void Next_TraitEveryOptionShares_IsNeverAsked()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("even0", step.Question?.Id);
        Assert.False(step.Trace!.Questions.Single(q => q.Id == "shared").IsEligible);
    }

    [Fact]
    public void Next_MaxTraitQuestionsAnswered_AsksOptionQuestion()
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxTraitQuestions = 2 }, CreateCatalog(evenTraits: 3));
        var evidence = Answered(("even0", AnswerValues.DontKnow), ("even1", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal(QuestionKinds.Option, step.Trace!.QuestionKind);
    }

    [Fact]
    public void Next_UnsettledDimensions_AsksTheOneWithTheLeastShortlistMass()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions = [Dimension("cuisine", "x", "y"), Dimension("format", "a", "b", "c", "d")],
            TraitQuestions = [],
        };
        var picker = CreatePicker(catalog: catalog);

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("format:a", step.Question?.Id);
        Assert.Equal("format", step.Trace!.Dimension);
    }

    [Fact]
    public void Next_DimensionsTieOnShortlistMass_AsksTheOneWithFewerQuestionsAsked()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions = [Dimension("first", "x", "y"), Dimension("second", "p", "q")],
            TraitQuestions = [new TraitQuestion { Id = "even0", Text = "even?", Trait = "even" }],
        };
        var picker = CreatePicker(Options with { MaxTraitQuestions = 1 }, catalog);
        var evidence = Answered(("first:x", AnswerValues.DontKnow), ("even0", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("second", step.Trace!.Dimension);
    }

    [Fact]
    public void Next_CandidatesBelowTheSpreadThreshold_AreNeverDrawn()
    {
        // Arrange
        var picker = CreatePicker(catalog: WeightedCatalog());

        // Act
        var asked = Enumerable.Range(1, 200).Select(seed => picker.Next(new Evidence(), seed).Question!.Id).ToList();

        // Assert
        Assert.All(asked, id => Assert.Contains(id, new[] { "main:a", "main:b" }));
    }

    [Fact]
    public void Next_SeededDraw_ChoosesTheBetterCandidateMoreOften()
    {
        // Arrange
        var picker = CreatePicker(catalog: WeightedCatalog());

        // Act
        var asked = Enumerable.Range(1, 300).Select(seed => picker.Next(new Evidence(), seed).Question!.Id).ToList();

        // Assert
        var better = asked.Count(id => id == "main:a");
        var worse = asked.Count(id => id == "main:b");
        Assert.True(worse > 0);
        Assert.True(better > worse * 1.5);
    }

    [Fact]
    public void Next_TraitWithGainBelowMinGain_IsSkippedForAnOptionQuestion()
    {
        // Arrange
        var catalog = WeakTraitCatalog();
        var strict = CreatePicker(Options with { MinGain = 0.05 }, catalog);
        var lenient = CreatePicker(Options with { MinGain = 0 }, catalog);

        // Act
        var skipped = strict.Next(new Evidence());
        var asked = lenient.Next(new Evidence());

        // Assert
        Assert.Equal(QuestionKinds.Option, skipped.Trace!.QuestionKind);
        Assert.Equal(QuestionKinds.Trait, asked.Trace!.QuestionKind);
        Assert.InRange(asked.Trace.Questions[0].Score, 1e-6, 0.05);
    }

    [Fact]
    public void Next_TraitGain_CountsOnlyUnsettledDimensions()
    {
        // Arrange
        var cuisine = new Question
        {
            Id = "cuisine",
            QueryPosition = 1,
            DropOrder = 1,
            Options =
            [
                TestQuiz.Option("x", new() { ["cuisineSplit"] = 1 }),
                TestQuiz.Option("y", new() { ["cuisineSplit"] = 0 }),
            ],
        };
        var format = new Question
        {
            Id = "format",
            QueryPosition = 2,
            DropOrder = 2,
            Options =
            [
                TestQuiz.Option("a", new() { ["formatSplit"] = 1 }),
                TestQuiz.Option("b", new() { ["formatSplit"] = 1 }),
                TestQuiz.Option("c", new() { ["formatSplit"] = 0 }),
                TestQuiz.Option("d", new() { ["formatSplit"] = 0 }),
            ],
        };
        var catalog = new QuestionCatalog
        {
            Questions = [cuisine, format],
            TraitQuestions =
            [
                new TraitQuestion { Id = "cuisineSplit", Text = "cuisine?", Trait = "cuisineSplit" },
                new TraitQuestion { Id = "formatSplit", Text = "format?", Trait = "formatSplit" },
            ],
        };
        var picker = CreatePicker(catalog: catalog);
        var evidence = Answered(("cuisine:x", AnswerValues.DontKnow), ("cuisine:y", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("formatSplit", step.Question?.Id);
        Assert.False(step.Trace!.Questions.Single(q => q.Id == "cuisineSplit").IsEligible);
    }

    [Fact]
    public void Next_LastQuestionWasInTheLeastSettledDimension_AsksAnotherUnsettledDimension()
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxTraitQuestions = 1 });
        var evidence = Answered(("even0", AnswerValues.DontKnow), ("format:a", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("cuisine:x", step.Question?.Id);
    }

    [Fact]
    public void Next_OnlyDimensionLeftWasAskedLast_AsksItAgain()
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxTraitQuestions = 1 });
        var evidence = Answered(
            ("even0", AnswerValues.DontKnow),
            ("cuisine:x", AnswerValues.DontKnow),
            ("cuisine:y", AnswerValues.DontKnow),
            ("format:a", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("format:b", step.Question?.Id);
    }

    [Fact]
    public void Next_QuestionsAfterYesReached_StopsAskingThatDimension()
    {
        // Arrange
        var picker = CreatePicker(Options with { QuestionsAfterYes = 1, MaxTraitQuestions = 1 });
        var evidence = Answered(
            ("even0", AnswerValues.DontKnow),
            ("format:a", AnswerValues.Yes),
            ("format:b", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.StartsWith("cuisine:", step.Question?.Id);
        Assert.DoesNotContain(step.Trace!.Questions, q => q.Id.StartsWith("format:"));
    }

    [Fact]
    public void Next_YesToAnOption_AsksFiveMoreQuestionsInThatDimension()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions = [Dimension("main", "a", "b", "c", "d", "e", "f", "g", "h")],
            TraitQuestions = [],
        };
        var picker = CreatePicker(catalog: catalog);
        var evidence = Answered(("main:a", AnswerValues.Yes));
        var asked = new List<string>();

        // Act
        while (picker.Next(evidence).Question is { } question && asked.Count < 10)
        {
            asked.Add(question.Id);
            evidence = evidence with { Answers = [.. evidence.Answers, new QuizAnswer(question.Id, AnswerValues.No)] };
        }

        // Assert
        Assert.Equal(5, asked.Count);
    }

    [Fact]
    public void Next_OnlyNoAnswers_AsksAboutEveryOption()
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                Dimension("format", "a", "b", "c", "d") with { AnyPrior = 1 },
                Dimension("cuisine", "x", "y") with { AnyPrior = 1 },
            ],
            TraitQuestions = [],
        };
        var picker = CreatePicker(catalog: catalog);
        var evidence = new Evidence();
        var asked = new List<string>();

        // Act
        while (picker.Next(evidence, 3).Question is { } question && asked.Count < 20)
        {
            asked.Add(question.Id);
            evidence = evidence with { Answers = [.. evidence.Answers, new QuizAnswer(question.Id, AnswerValues.No)] };
        }

        // Assert
        Assert.Equal(
            ["cuisine:x", "cuisine:y", "format:a", "format:b", "format:c", "format:d"],
            asked.Order());
    }

    [Fact]
    public void Next_DontKnowToTraitQuestion_CountsTowardsTraitLimit()
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxTraitQuestions = 1 }, CreateCatalog(evenTraits: 2));
        var evidence = Answered(("even0", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal(QuestionKinds.Option, step.Trace!.QuestionKind);
        Assert.Equal(1, step.Trace.TraitCount);
    }

    [Fact]
    public void Next_DimensionWithNoOptionLeftToAsk_CountsAsSettled()
    {
        // Arrange
        var format = Dimension("format", "a", "b") with { AnyPrior = 1 };
        var catalog = new QuestionCatalog { Questions = [format], TraitQuestions = [] };
        var picker = CreatePicker(catalog: catalog);
        var evidence = Answered(("format:a", AnswerValues.DontKnow), ("format:b", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Null(step.Question);
        Assert.Equal(StopReasons.Settled, step.Trace!.StopReason);
    }

    [Fact]
    public void Next_NonRelevanceDimensionWithoutAlwaysAsk_IsNeverAsked()
    {
        // Arrange
        var catalog = CreateCatalog() with { Questions = [Dimension("cuisine", "x"), Time with { AlwaysAsk = false }] };
        var picker = CreatePicker(catalog: catalog);
        var evidence = Answered(("cuisine:x", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Null(step.Question);
        Assert.Equal(StopReasons.Settled, step.Trace!.StopReason);
    }

    [Fact]
    public void Next_AnswerWithUnknownQuestionId_CountsTowardsNothing()
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxQuestions = 1 });
        var evidence = Answered(("bogus", AnswerValues.Yes));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.NotNull(step.Question);
        Assert.Equal(0, step.Trace!.AnswerCount);
    }

    [Fact]
    public void Next_SameQuestionAnsweredTwice_CountsOnce()
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxQuestions = 2 });
        var evidence = Answered(("even0", AnswerValues.DontKnow), ("even0", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.NotNull(step.Question);
        Assert.Equal(1, step.Trace!.AnswerCount);
    }

    [Fact]
    public void Next_AllRelevanceDimensionsSettled_AsksAlwaysAskQuestionOnce()
    {
        // Arrange
        var picker = CreatePicker();
        var evidence = Answered(
            [.. new[] { "format:a", "format:b", "format:c", "format:d", "cuisine:x", "cuisine:y" }
                .Select(id => (id, AnswerValues.DontKnow))]);

        // Act
        var asked = picker.Next(evidence);
        var done = picker.Next(evidence with { Answers = [.. evidence.Answers, new QuizAnswer("time:quick", AnswerValues.DontKnow)] });

        // Assert
        Assert.Equal("time:quick", asked.Question?.Id);
        Assert.Equal(QuestionKinds.AlwaysAsk, asked.Trace!.QuestionKind);
        Assert.Equal(0.95, asked.Progress);
        Assert.Null(done.Question);
        Assert.Equal(StopReasons.Settled, done.Trace!.StopReason);
        Assert.Equal(1, done.Progress);
    }

    [Fact]
    public void Next_MaxQuestionsReachedWithAlwaysAskLeft_AsksItAnyway()
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxQuestions = 1 });
        var evidence = Answered(("even0", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal("time:quick", step.Question?.Id);
    }

    [Fact]
    public void Next_MaxQuestionsReachedAndAlwaysAskAnswered_ReturnsDone()
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxQuestions = 1 });
        var evidence = Answered(("time:quick", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Null(step.Question);
        Assert.Equal(StopReasons.MaxQuestions, step.Trace!.StopReason);
        Assert.Equal(1, step.Progress);
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public void Next_AnswersPlusAlwaysAskReachMaxQuestions_AsksAlwaysAskNext(int maxQuestions, bool expected)
    {
        // Arrange
        var picker = CreatePicker(Options with { MaxQuestions = maxQuestions });
        var evidence = Answered(("even0", AnswerValues.DontKnow), ("format:a", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal(expected, step.Question?.Id == "time:quick");
    }

    [Fact]
    public void Next_NoSeed_PicksTheBestAndBreaksTiesByConfigOrder()
    {
        // Arrange
        var picker = CreatePicker(catalog: CreateCatalog(evenTraits: 4));

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal("even0", step.Question?.Id);
    }

    [Fact]
    public void Next_SameSeedAndAnswers_AsksTheSameQuestion()
    {
        // Arrange
        var picker = CreatePicker(catalog: CreateCatalog(evenTraits: 12));
        var evidence = Answered(("even0", AnswerValues.DontKnow));

        // Act
        var first = picker.Next(evidence, 7);
        var second = picker.Next(evidence, 7);

        // Assert
        Assert.Equal(first.Question, second.Question);
    }

    [Fact]
    public void Next_DifferentSeeds_CanAskDifferentQuestions()
    {
        // Arrange
        var picker = CreatePicker(catalog: CreateCatalog(evenTraits: 12));

        // Act
        var questions = Enumerable.Range(1, 30).Select(seed => picker.Next(new Evidence(), seed).Question?.Id).ToList();

        // Assert
        Assert.True(questions.Distinct().Count() > 1);
    }

    [Fact]
    public void Next_NoAnswers_ReportsNoProgress()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Equal(0, step.Progress, 9);
    }

    [Fact]
    public void Next_DontKnowAnswersWithoutYes_ReportsHalfTheShareOfOptionsAsked()
    {
        // Arrange
        var picker = CreatePicker();
        var evidence = Answered(("even0", AnswerValues.DontKnow), ("format:a", AnswerValues.DontKnow));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal(0.5 * 1 / 4 / 2, step.Progress, 9);
    }

    [Fact]
    public void Next_AnswersAfterYes_ReportsHalfPlusShareOfQuestionsAfterYes()
    {
        // Arrange
        var picker = CreatePicker();
        var evidence = Answered(("format:a", AnswerValues.Yes), ("format:b", AnswerValues.No));

        // Act
        var step = picker.Next(evidence);

        // Assert
        Assert.Equal((0.5 + 0.5 * 1 / 5) / 2, step.Progress, 9);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Next_MixedAnswers_NeverReportsLessProgress(int seed)
    {
        // Arrange
        var catalog = new QuestionCatalog
        {
            Questions =
            [
                Dimension("format", "a", "b", "c", "d", "e", "f", "g", "h") with { AnyPrior = 1 },
                Dimension("cuisine", "x", "y", "z") with { AnyPrior = 1 },
                Time,
            ],
            TraitQuestions = [new TraitQuestion { Id = "even0", Text = "even?", Trait = "even" }],
        };
        var picker = CreatePicker(catalog: catalog);
        var random = new Random(seed);
        string[] values = [AnswerValues.Yes, AnswerValues.No, AnswerValues.DontKnow];
        var evidence = new Evidence();
        var progress = new List<double>();

        // Act
        QuizStep step;
        do
        {
            step = picker.Next(evidence, seed);
            progress.Add(step.Progress);
            if (step.Question is { } question)
            {
                var answer = new QuizAnswer(question.Id, values[random.Next(values.Length)]);
                evidence = evidence with { Answers = [.. evidence.Answers, answer] };
            }
        }
        while (step.Question is not null && progress.Count < 30);

        // Assert
        Assert.Null(step.Question);
        Assert.Equal(progress.Order(), progress);
    }

    [Fact]
    public void Next_QuestionAsked_TracesItAsChosenWithoutStopReason()
    {
        // Arrange
        var picker = CreatePicker();

        // Act
        var step = picker.Next(new Evidence());

        // Assert
        Assert.Null(step.Trace!.StopReason);
        Assert.Equal(step.Question!.Id, step.Trace.Questions[0].Id);
        Assert.True(step.Trace.Questions[0].IsChosen);
        Assert.Single(step.Trace.Questions, q => q.IsChosen);
    }

    [Fact]
    public void Next_SimulatedQuizOfDontKnowAnswers_StopsOnlyWhenEveryRelevanceOptionWasAsked()
    {
        // Arrange
        var options = Options with { MaxQuestions = 100 };
        var catalog = CreateCatalog();
        var picker = CreatePicker(options, catalog);
        var statusCalculator = new QuizStatusCalculator(catalog, options);
        var calculator = new TasteCalculator(catalog, options);
        var evidence = new Evidence();

        // Act
        QuizStep step;
        var guard = 0;
        while ((step = picker.Next(evidence, 3)).Question is { } question && guard++ < 100)
        {
            evidence = evidence with { Answers = [.. evidence.Answers, new QuizAnswer(question.Id, AnswerValues.DontKnow)] };
        }

        // Assert
        var status = statusCalculator.Calculate(evidence, calculator.Calculate(evidence));
        Assert.Equal(StopReasons.Settled, step.Trace!.StopReason);
        Assert.All(status.Dimensions.Where(d => d.IsRelevance), d => Assert.Empty(d.AskableOptions));
    }
}
