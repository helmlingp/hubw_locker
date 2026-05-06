using System.Security.Cryptography;
using System.Text;

namespace hubw_locker.Services;

public static class RandomGenerators
{
    private const string PasswordCharacters = "ABCDEFGHJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!@#$%^&*?_-";

    public static int RandomNumber(int min, int max)
    {
        return Random.Shared.Next(min, max);
    }

    public static string RandomString(int size, bool lowerCase = false)
    {
        var builder = new StringBuilder(size);
        var offset = lowerCase ? 'a' : 'A';
        const int lettersOffset = 26;

        for (var index = 0; index < size; index++)
        {
            var character = (char)Random.Shared.Next(offset, offset + lettersOffset);
            builder.Append(character);
        }

        return lowerCase ? builder.ToString().ToLowerInvariant() : builder.ToString();
    }

    public static string RandomPassword(int length)
    {
        return GeneratePassword(length);
    }

    public static string CreateRandomPassword(int length)
    {
        return GeneratePassword(length);
    }

    private static string GeneratePassword(int length)
    {
        if (length <= 0)
            return string.Empty;

        var characters = new char[length];

        for (var index = 0; index < length; index++)
        {
            var charIndex = RandomNumberGenerator.GetInt32(0, PasswordCharacters.Length);
            characters[index] = PasswordCharacters[charIndex];
        }

        return new string(characters);
    }
}
