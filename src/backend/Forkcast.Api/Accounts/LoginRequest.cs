namespace Forkcast.Api.Accounts;

public sealed class LoginRequest
{
    public string? UserName { get; init; }
    public string? Password { get; init; }

    public Dictionary<string, string[]> GetErrors()
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(UserName))
        {
            errors["userName"] = ["Enter your username."];
        }
        else if (UserName.Trim().Length > SetupRequest.MaxUserNameLength)
        {
            errors["userName"] = [$"The username can be at most {SetupRequest.MaxUserNameLength} characters."];
        }

        if (string.IsNullOrEmpty(Password))
        {
            errors["password"] = ["Enter your password."];
        }
        else if (Password.Length > SetupRequest.MaxPasswordLength)
        {
            errors["password"] = [$"The password can be at most {SetupRequest.MaxPasswordLength} characters."];
        }

        return errors;
    }
}
