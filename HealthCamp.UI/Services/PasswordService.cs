using System.Text.RegularExpressions;

namespace HealthCamp.UI.Services;

public partial class PasswordService : IPasswordService
{
    public string Hash(string password)
    {
        return BCrypt.Net.BCrypt.EnhancedHashPassword(password, workFactor: 12);
    }

    public bool Verify(string password, string passwordHash)
    {
        return BCrypt.Net.BCrypt.EnhancedVerify(password, passwordHash);
    }

    public bool IsStrong(string password)
    {
        return password.Length >= 8
               && UpperCaseRegex().IsMatch(password)
               && LowerCaseRegex().IsMatch(password)
               && DigitRegex().IsMatch(password)
               && SymbolRegex().IsMatch(password);
    }

    [GeneratedRegex("[A-Z]")]
    private static partial Regex UpperCaseRegex();

    [GeneratedRegex("[a-z]")]
    private static partial Regex LowerCaseRegex();

    [GeneratedRegex("[0-9]")]
    private static partial Regex DigitRegex();

    [GeneratedRegex("[^a-zA-Z0-9]")]
    private static partial Regex SymbolRegex();
}
