
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Infrastructure;
using PasswordManager.Models;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public sealed partial class EntryEditorViewModel : ViewModelBase
{
    private readonly VaultSession _session;
    private readonly VaultEntry? _original;
    private readonly Action<bool> _onClose;

    [ObservableProperty] private string _service;
    [ObservableProperty] private string _login;
    [ObservableProperty] private string _url;
    [ObservableProperty] private string _notes;
    [ObservableProperty] private string _errorMessage = string.Empty;

    internal EntryEditorViewModel(VaultSession session, VaultEntry? entry, Action<bool> onClose)
    {
        _session = session;
        _original = entry;
        _onClose = onClose;
        Title = entry is null ? "Новая запись" : "Редактирование записи";
        _service = entry?.Service ?? string.Empty;
        _login = entry?.Login ?? string.Empty;
        _url = entry?.Url ?? string.Empty;
        _notes = entry?.Notes ?? string.Empty;
    }

    internal string InitialPassword => _original?.Password ?? string.Empty;

    internal string GeneratePassword() => PasswordGenerator.Generate(_session.Preferences.Generator).Password;

    internal bool Save(string password)
    {
        var entry = new VaultEntry(_original?.Id ?? Guid.NewGuid(), Service.Trim(), Login.Trim(), password,
            Url.Trim(), Notes);
        try
        {
            if (_original is null)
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

        _onClose(true);
        return true;
    }

    [RelayCommand]
    private void Cancel() => _onClose(false);
}
