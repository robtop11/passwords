using System.Numerics;
using System.Security.Cryptography;
using PasswordManager.Models;

namespace PasswordManager.Services;

internal static class PasswordGenerator
{
    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Digits = "0123456789";
    private const string Symbols = "!#$%&()*+,-./:;<=>?@[]^_{|}~";

    public static (string Password, int EntropyBits) Generate(PasswordOptions options)
    {
        if (!options.IsValid())
        {
            throw new ArgumentException("Укажите допустимую длину и выберите хотя бы один набор символов.");
        }

        List<string> groups = [];
        if (options.Lowercase) groups.Add(Lowercase);
        if (options.Uppercase) groups.Add(Uppercase);
        if (options.Digits) groups.Add(Digits);
        if (options.Symbols) groups.Add(Symbols);

        var alphabet = string.Concat(groups);
        var password = string.Create(options.Length, (alphabet, groups), static (buffer, state) =>
        {
            // Повторяем выбор, пока в пароле не встретятся все выбранные наборы.
            do
            {
                for (var index = 0; index < buffer.Length; index++)
                {
                    // index — место в пароле. GetInt32 выбирает индекс символа в алфавите, исключая верхнюю границу.
                    buffer[index] = state.alphabet[RandomNumberGenerator.GetInt32(state.alphabet.Length)];
                }
            }
            while (!HasAllGroups(buffer, state.groups));
        });

        return (password, EstimateEntropy(options.Length, alphabet.Length, groups));
    }

    private static bool HasAllGroups(ReadOnlySpan<char> password, List<string> groups)
    {
        foreach (var group in groups)
        {
            if (password.IndexOfAny(group.AsSpan()) < 0)
            {
                return false;
            }
        }
        return true;
    }

    private static int EstimateEntropy(int length, int alphabetSize, List<string> groups)
    {
        // Включения и исключения дают число последовательностей со всеми выбранными наборами.
        double combinations = 0;
        for (var mask = 0; mask < (1 << groups.Count); mask++)
        {
            var remaining = alphabetSize;
            for (var index = 0; index < groups.Count; index++)
            {
                if ((mask & (1 << index)) != 0)
                {
                    remaining -= groups[index].Length;
                }
            }
            var sign = BitOperations.PopCount((uint)mask) % 2 == 0 ? 1 : -1;
            combinations += sign * Math.Pow(remaining, length);
        }
        return (int)Math.Round(Math.Log2(combinations));
    }
}
