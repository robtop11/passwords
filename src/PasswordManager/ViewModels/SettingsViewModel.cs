using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Infrastructure;
using PasswordManager.Models;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly VaultSession _session;

    [ObservableProperty] private string _clipboardSeconds;
    [ObservableProperty] private string _status = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;

    internal SettingsViewModel(VaultSession session)
    {
        _session = session;
        Title = "Настройки";
        _clipboardSeconds = session.Preferences.ClipboardSeconds.ToString();
        Options = new PasswordOptionsViewModel(session.Preferences.Generator);
    }

    public PasswordOptionsViewModel Options { get; }
    public string ClipboardLabel =>
        $"Очистка буфера обмена, сек. ({VaultPreferences.MinimumClipboardSeconds}–{VaultPreferences.MaximumClipboardSeconds})";

    [RelayCommand]
    private void Save()
    {
        Status = string.Empty;
        if (!int.TryParse(ClipboardSeconds, out var seconds) ||
            seconds is < VaultPreferences.MinimumClipboardSeconds or > VaultPreferences.MaximumClipboardSeconds)
        {
            ErrorMessage = $"Укажите интервал от {VaultPreferences.MinimumClipboardSeconds} до {VaultPreferences.MaximumClipboardSeconds} секунд.";
            return;
        }

        try
        {
            _session.SavePreferences(new VaultPreferences(seconds, Options.Read()));
            ErrorMessage = string.Empty;
            Status = "Настройки сохранены.";
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
        }
    }
}
