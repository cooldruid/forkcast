namespace Forkcast.Domain.Questions;

public sealed record QuestionCatalog
{
    public required IReadOnlyList<Question> Questions { get; init; }
    public IReadOnlyList<TraitQuestion> TraitQuestions { get; init; } = [];
    public IReadOnlyDictionary<string, IReadOnlyList<string>> AlsoAvoided { get; init; } =
        new Dictionary<string, IReadOnlyList<string>>();

    public IEnumerable<OptionQuestion> GetOptionQuestions() =>
        Questions.SelectMany(q => q.Options.Select(o => new OptionQuestion(q, o)));

    public IEnumerable<GroupQuestion> GetGroupQuestions() =>
        Questions.SelectMany(q => q.Groups.Select(g => new GroupQuestion(q, g, g.Options)));

    public IReadOnlyList<string> GetErrors()
    {
        var errors = new List<string>();

        if (Questions.Count == 0)
        {
            errors.Add("At least one question is required.");
        }

        AddDuplicateErrors(errors, "question id", Questions.Select(q => q.Id));
        AddDuplicateErrors(errors, "queryPosition", Questions.Select(q => q.QueryPosition));
        AddDuplicateErrors(errors, "dropOrder", Questions.Select(q => q.DropOrder));

        foreach (var question in Questions)
        {
            if (string.IsNullOrWhiteSpace(question.Id))
            {
                errors.Add("A question has a blank id.");
            }

            if (question.AnyPrior <= 0)
            {
                errors.Add($"Question '{question.Id}' needs a positive anyPrior.");
            }

            if (question.Options.Count == 0)
            {
                errors.Add($"Question '{question.Id}' has no options.");
            }

            AddDuplicateErrors(errors, $"option id in question '{question.Id}'", question.Options.Select(o => o.Id));

            foreach (var group in question.Groups)
            {
                if (string.IsNullOrWhiteSpace(group.Label))
                {
                    errors.Add($"Group '{question.Id}/{group.Id}' has a blank label.");
                }

                if (group.Text is not null && string.IsNullOrWhiteSpace(group.Text))
                {
                    errors.Add($"Group '{question.Id}/{group.Id}' has a blank text.");
                }
            }

            foreach (var option in question.Options)
            {
                if (string.IsNullOrWhiteSpace(option.Id) || string.IsNullOrWhiteSpace(option.Label))
                {
                    errors.Add($"Question '{question.Id}' has an option with a blank id or label.");
                }

                if (option.Text is not null && string.IsNullOrWhiteSpace(option.Text))
                {
                    errors.Add($"Option '{question.Id}/{option.Id}' has a blank text.");
                }

                if (option.Prior <= 0)
                {
                    errors.Add($"Option '{question.Id}/{option.Id}' needs a positive prior.");
                }

                if (option.Traits.Values.Any(v => v is < 0 or > 1))
                {
                    errors.Add($"Option '{question.Id}/{option.Id}' has a trait value outside [0, 1].");
                }

                if (option.MaxMinutes <= 0)
                {
                    errors.Add($"Option '{question.Id}/{option.Id}' needs a positive maxMinutes.");
                }

                if (option.Terms.Count == 0 || option.Terms.Any(string.IsNullOrWhiteSpace))
                {
                    errors.Add($"Option '{question.Id}/{option.Id}' needs at least one term and no blank terms.");
                }
            }
        }

        AddTraitQuestionErrors(errors);

        return errors;
    }

    private void AddTraitQuestionErrors(List<string> errors)
    {
        AddDuplicateErrors(errors, "trait question id", TraitQuestions.Select(q => q.Id));

        var optionQuestionIds = GetOptionQuestions().Select(q => q.Id).ToHashSet();
        var traits = Questions.SelectMany(q => q.Options).SelectMany(o => o.Traits.Keys).ToHashSet();

        foreach (var question in TraitQuestions)
        {
            if (string.IsNullOrWhiteSpace(question.Id) || string.IsNullOrWhiteSpace(question.Text))
            {
                errors.Add($"Trait question '{question.Id}' has a blank id or text.");
            }

            if (optionQuestionIds.Contains(question.Id))
            {
                errors.Add($"Trait question '{question.Id}' has the same id as an option question.");
            }

            if (!traits.Contains(question.Trait))
            {
                errors.Add($"Trait question '{question.Id}' asks about trait '{question.Trait}', which no option defines.");
            }
        }
    }

    private static void AddDuplicateErrors<T>(List<string> errors, string name, IEnumerable<T> values) =>
        errors.AddRange(values
            .GroupBy(v => v)
            .Where(g => g.Count() > 1)
            .Select(g => $"Duplicate {name}: '{g.Key}'."));
}
