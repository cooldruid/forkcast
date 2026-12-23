namespace Forkcast.Infrastructure.Mealie;

internal sealed record MealieTag(Guid? Id, Guid? GroupId, string? Name, string? Slug);
