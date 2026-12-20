using CommunityToolkit.Mvvm.ComponentModel;
using PasswordManager.Models;

namespace PasswordManager.ViewModels;

public sealed partial class PasswordOptionsViewModel : ObservableObject
{
    [ObservableProperty] private string _length = string.Empty;
    [ObservableProperty] private bool _lowercase;
    [ObservableProperty] private bool _uppercase;
    [ObservableProperty] private bool _digits;
    [ObservableProperty] private bool _symbols;

    internal PasswordOptionsViewModel(PasswordOptions options) => Load(options);

    public string LengthLabel => $"Длина пароля ({PasswordOptions.MinimumLength}–{PasswordOptions.MaximumLength})";

    internal void Load(PasswordOptions options)
    {
        Length = options.Length.ToString();
        Lowercase = options.Lowercase;
        Uppercase = options.Uppercase;
        Digits = options.Digits;
        Symbols = options.Symbols;
    }

    internal PasswordOptions Read()
    {
        if (!int.TryParse(Length, out var length) ||
            length is < PasswordOptions.MinimumLength or > PasswordOptions.MaximumLength)
        {
            throw new ArgumentException($"Укажите длину от {PasswordOptions.MinimumLength} до {PasswordOptions.MaximumLength}.");
        }
        if (!(Lowercase || Uppercase || Digits || Symbols))
        {
            throw new ArgumentException("Выберите хотя бы один набор символов.");
        }
        return new PasswordOptions(length, Lowercase, Uppercase, Digits, Symbols);
    }
}
