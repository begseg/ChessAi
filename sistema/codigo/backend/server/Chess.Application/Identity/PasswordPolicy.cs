namespace Chess.Application.Identity;

/// <summary>Functional password policy mirrored from the Chess reference registration flow.</summary>
public static class PasswordPolicy
{
    public static bool IsSatisfiedBy(string? password) =>
        !string.IsNullOrEmpty(password) &&
        password.Length >= 3 &&
        password.Any(char.IsUpper) &&
        password.Count(char.IsDigit) >= 3 &&
        password.Count(character => !char.IsLetterOrDigit(character)) >= 2;
}
