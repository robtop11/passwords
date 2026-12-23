
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Infrastructure;
using PasswordManager.Models;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public sealed partial class EntryEditorViewModel : ViewModelBase
{
    private readonly VaultSession _session;
    private readonly Guid _id;
    private readonly bool _isNew;
    private EncryptedValue? _password;
    private readonly Action<bool> _onClose;

    [ObservableProperty] private string _service;
    [ObservableProperty] private string _login;
    [ObservableProperty] private string _url;
    [ObservableProperty] private string _notes;
    [ObservableProperty] private string _errorMessage = string.Empty;

    internal EntryEditorViewModel(VaultSession session, VaultEntry? entry, Action<bool> onClose)
    {
        _session = session;
        // Для новой записи создаём Id. При редактировании сохраняем исходный Id даже при смене логина.
        _id = entry?.Id ?? Guid.NewGuid();
        _isNew = entry is null;
        // Карточка получает шифротекст, поэтому для правки заметки пароль раскрывать не нужно.
        _password = entry?.Password;
        _onClose = onClose;
        Title = entry is null ? "Новая запись" : "Редактирование записи";
        _service = entry?.Service ?? string.Empty;
        _login = entry?.Login ?? string.Empty;
        _url = entry?.Url ?? string.Empty;
        _notes = entry?.Notes ?? string.Empty;
    }

    internal bool HasPassword => _password is not null;

    internal string? RevealPassword()
    {
        try
        {
            return _password is null ? string.Empty : _session.RevealPassword(_id, _password);
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
            return null;
        }
    }

    internal bool SetPassword(ReadOnlySpan<char> password)
    {
        try
        {
            _password = password.IsEmpty ? null : _session.ProtectPassword(_id, password);
            return true;
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
            return false;
        }
    }

    internal string GeneratePassword() => PasswordGenerator.Generate(_session.Preferences.Generator).Password;

    internal bool Save()
    {
        if (_password is null)
        {
            ErrorMessage = "Введите пароль записи.";
            return false;
        }

        var entry = new VaultEntry(_id, Service.Trim(), Login.Trim(), _password, Url.Trim(), Notes);
        try
        {
            if (_isNew)
            {
                _session.Add(entry);
            }
            else
            {
                _session.Update(entry);
            }
        }
        catch (Exception error) when (VaultErrors.Message(error) is { } message)
        {
            ErrorMessage = message;
            return false;
        }

        // В MainViewModel.CloseEditor значение true означает, что список нужно обновить после сохранения.
        _onClose(true);
        return true;
    }

    [RelayCommand]
    private void Cancel() => _onClose(false);
}
