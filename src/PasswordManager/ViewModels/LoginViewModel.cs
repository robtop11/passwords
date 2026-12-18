
using CommunityToolkit.Mvvm.ComponentModel;
using PasswordManager.Infrastructure;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public sealed partial class LoginViewModel : ViewModelBase
{
    private const int MinimumPasswordLength = 12;
    private readonly VaultSession _session;
    private readonly Action _onUnlocked;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    [NotifyPropertyChangedFor(nameof(SubmitLabel))]
    private bool _isFirstRun;

    [ObservableProperty] private string _errorMessage = string.Empty;

    internal LoginViewModel(VaultSession session, Action onUnlocked)
    {
        _session = session;
        _onUnlocked = onUnlocked;
        RefreshMode();
    }

    public string Heading => IsFirstRun ? "Создание хранилища" : "Вход в хранилище";
    public string SubmitLabel => IsFirstRun ? "Создать хранилище" : "Войти";
    public string PasswordHint => $"Минимум {MinimumPasswordLength} символов.";

    public void Submit(ReadOnlySpan<char> password, ReadOnlySpan<char> confirmation)
    {
        ErrorMessage = string.Empty;
        var create = IsFirstRun;
        if (!RefreshMode())
        {
            return;
        }

        if (IsFirstRun != create)
        {
            ErrorMessage = "Режим входа изменился. Введите мастер-пароль ещё раз.";
            return;
        }

        if (password.IsEmpty || (create && password.IsWhiteSpace()))
        {
            ErrorMessage = "Введите мастер-пароль.";
            return;
        }

        if (create && password.Length < MinimumPasswordLength)
        {
            ErrorMessage = $"Мастер-пароль должен содержать минимум {MinimumPasswordLength} символов.";
            return;
        }

        if (create && !password.SequenceEqual(confirmation))
        {
            ErrorMessage = "Мастер-пароли не совпадают.";
            return;
        }

        try
        {
            if (create)
            {
                _session.Create(password);
            }
            else
            {
                _session.Unlock(password);
            }
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
            return;
        }

        _onUnlocked();
    }

    private bool RefreshMode()
    {
        try
        {
            IsFirstRun = !_session.Exists();
            return true;
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
            return false;
        }
    }
}
