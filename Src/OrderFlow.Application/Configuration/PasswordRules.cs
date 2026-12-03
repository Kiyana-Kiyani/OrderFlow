namespace OrderFlow.Application.Configuration;

public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxFailedAttempts = 5;
    public const int LockoutMinutes = 15;
}
