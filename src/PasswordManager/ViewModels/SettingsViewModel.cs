using System.IO;
using System.Security.Cryptography;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Infrastructure;
using PasswordManager.Models;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly VaultSession _session;
    private readonly Action _onRestored;
    private string? _backupPath;

    [ObservableProperty] private string _clipboardSeconds;
    [ObservableProperty] private string _status = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;
    [ObservableProperty] private int _selectedTab;
    [ObservableProperty] private string _backupName = string.Empty;

    internal SettingsViewModel(VaultSession session, Action onRestored)
    {
        _session = session;
        _onRestored = onRestored;
        Title = "Настройки";
        _clipboardSeconds = session.Preferences.ClipboardSeconds.ToString();
        Options = new PasswordOptionsViewModel(session.Preferences.Generator);
    }

    public PasswordOptionsViewModel Options { get; }
    public string PasswordHint => $"Минимум {VaultSession.MinimumPasswordLength} символов.";
    public string ClipboardLabel =>
        $"Очистка буфера обмена, сек. ({VaultPreferences.MinimumClipboardSeconds}–{VaultPreferences.MaximumClipboardSeconds})";

    internal void OpenBackups() => SelectedTab = 2;

    partial void OnSelectedTabChanged(int value) => ClearMessages();

    private void ClearMessages()
    {
        Status = string.Empty;
        ErrorMessage = string.Empty;
    }

    internal void ChangePassword(ReadOnlySpan<char> current, ReadOnlySpan<char> password, ReadOnlySpan<char> confirmation)
    {
        ClearMessages();
        if (!password.SequenceEqual(confirmation))
        {
            ErrorMessage = "Новые мастер-пароли не совпадают.";
            return;
        }

        try
        {
            _session.ChangePassword(current, password);
            Status = "Мастер-пароль изменён. Записи и настройки перешифрованы.";
        }
        catch (AuthenticationTagMismatchException)
        {
            ErrorMessage = "Текущий мастер-пароль введён неверно.";
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
        }
    }

    internal void ExportBackup(string path)
    {
        ClearMessages();
        try
        {
            _session.ExportBackup(path);
            Status = $"Зашифрованная копия сохранена в файле «{Path.GetFileName(path)}».";
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
        }
    }

    internal void SelectBackup(string path)
    {
        ClearMessages();
        _backupPath = path;
        BackupName = Path.GetFileName(path);
    }

    // Делегат confirmReplacement принимает число записей из копии и возвращает решение пользователя.
    internal void ImportBackup(ReadOnlySpan<char> password, Func<int, bool> confirmReplacement)
    {
        ClearMessages();
        if (string.IsNullOrEmpty(_backupPath))
        {
            ErrorMessage = "Выберите JSON-файл резервной копии.";
            return;
        }

        try
        {
            if (!_session.ImportBackup(_backupPath, password, confirmReplacement))
            {
                Status = "Импорт отменён.";
                return;
            }
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
            return;
        }

        _onRestored();
    }

    [RelayCommand]
    private void Save()
    {
        ClearMessages();
        if (!int.TryParse(ClipboardSeconds, out var seconds) ||
            seconds is < VaultPreferences.MinimumClipboardSeconds or > VaultPreferences.MaximumClipboardSeconds)
        {
            ErrorMessage = $"Укажите интервал от {VaultPreferences.MinimumClipboardSeconds} до {VaultPreferences.MaximumClipboardSeconds} секунд.";
            return;
        }

        try
        {
            _session.SavePreferences(new VaultPreferences(seconds, Options.Read()));
            Status = "Настройки сохранены.";
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
        }
    }
}
