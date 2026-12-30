namespace Forkcast.Api.Accounts;

public sealed class SetupRequest
{
    public const int MaxUserNameLength = 50;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    public string? UserName { get; init; }
    public string? Password { get; init; }

    public Dictionary<string, string[]> GetErrors()
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(UserName) || UserName.Trim().Length > MaxUserNameLength)
        {
            errors["userName"] = [$"The username must be 1 to {MaxUserNameLength} characters."];
        }

        if (Password is null || Password.Length is < MinPasswordLength or > MaxPasswordLength)
        {
            errors["password"] = [$"The password must be {MinPasswordLength} to {MaxPasswordLength} characters."];
        }

        return errors;
    }
}
