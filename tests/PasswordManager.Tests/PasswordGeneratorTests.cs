using PasswordManager.Models;
using PasswordManager.Services;
using Xunit;

namespace PasswordManager.Tests;

public class PasswordGeneratorTests
{
    [Fact(DisplayName = "Генератор создаёт пароль длиной 16 символов")]
    public void Generate_ReturnsRequestedLength()
    {
        // Выражение with создаёт копию настроек с другой длиной. Значение Default остаётся прежним.
        var options = PasswordOptions.Default with { Length = 16 };

        var result = PasswordGenerator.Generate(options);

        Assert.Equal(16, result.Password.Length);
    }

    [Fact(DisplayName = "Если выбраны только цифры, пароль состоит из 128 цифр")]
    public void Generate_DigitsOnly_Returns128Digits()
    {
        var options = new PasswordOptions(128, Lowercase: false, Uppercase: false, Digits: true, Symbols: false);

        var result = PasswordGenerator.Generate(options);

        Assert.Equal(128, result.Password.Length);
        Assert.All(result.Password, c => Assert.InRange(c, '0', '9'));
    }

    [Fact(DisplayName = "Пароль из 8 символов содержит все четыре выбранные группы")]
    public void Generate_AllGroups_IncludesEachGroup()
    {
        var options = new PasswordOptions(8, Lowercase: true, Uppercase: true, Digits: true, Symbols: true);

        var password = PasswordGenerator.Generate(options).Password;

        Assert.Equal(8, password.Length);
        Assert.Contains(password, char.IsAsciiLetterLower);
        Assert.Contains(password, char.IsAsciiLetterUpper);
        Assert.Contains(password, char.IsAsciiDigit);
        Assert.Contains(password, c => char.IsPunctuation(c) || char.IsSymbol(c));
    }

    [Fact(DisplayName = "Генератор отклоняет длину 7 символов")]
    public void Generate_LengthBelowMinimum_ThrowsArgumentException()
    {
        var options = PasswordOptions.Default with { Length = 7 };

        Assert.Throws<ArgumentException>(() => PasswordGenerator.Generate(options));
    }

    [Fact(DisplayName = "Генератор отклоняет длину 129 символов")]
    public void Generate_LengthAboveMaximum_ThrowsArgumentException()
    {
        var options = PasswordOptions.Default with { Length = 129 };

        Assert.Throws<ArgumentException>(() => PasswordGenerator.Generate(options));
    }

    [Fact(DisplayName = "Генератор отклоняет запрос без выбранных групп символов")]
    public void Generate_NoGroupsSelected_ThrowsArgumentException()
    {
        var options = new PasswordOptions(16, Lowercase: false, Uppercase: false, Digits: false, Symbols: false);

        Assert.Throws<ArgumentException>(() => PasswordGenerator.Generate(options));
    }
}
