namespace PasswordManager.Models;

internal sealed record PasswordOptions(int Length, bool Lowercase, bool Uppercase, bool Digits, bool Symbols)
{
    public const int MinimumLength = 8;
    public const int MaximumLength = 128;
    public static PasswordOptions Default { get; } = new(20, true, true, true, true);

    public bool IsValid() => Length is >= MinimumLength and <= MaximumLength &&
        (Lowercase || Uppercase || Digits || Symbols);
}

internal sealed record VaultPreferences(int ClipboardSeconds, PasswordOptions Generator)
{
    public const int MinimumClipboardSeconds = 5;
    public const int MaximumClipboardSeconds = 300;
    public static VaultPreferences Default { get; } = new(30, PasswordOptions.Default);

    public bool IsValid() => ClipboardSeconds is >= MinimumClipboardSeconds and <= MaximumClipboardSeconds &&
        Generator?.IsValid() == true;
}

internal sealed record VaultContent(VaultEntry[] Entries, VaultPreferences Preferences)
{
    public static VaultContent Empty { get; } = new([], VaultPreferences.Default);
}
