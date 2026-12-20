using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Infrastructure;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public sealed partial class PasswordGeneratorViewModel : ViewModelBase
{
    private readonly VaultSession _session;
    private readonly ClipboardService _clipboard;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CopyCommand))]
    private string _result = string.Empty;

    [ObservableProperty] private string _strength = string.Empty;
    [ObservableProperty] private string _status = string.Empty;
    [ObservableProperty] private string _errorMessage = string.Empty;

    internal PasswordGeneratorViewModel(VaultSession session, ClipboardService clipboard)
    {
        _session = session;
        _clipboard = clipboard;
        Title = "Генератор паролей";
        Options = new PasswordOptionsViewModel(session.Preferences.Generator);
    }

    public PasswordOptionsViewModel Options { get; }

    [RelayCommand]
    private void Generate()
    {
        Status = string.Empty;
        try
        {
            var (password, bits) = PasswordGenerator.Generate(Options.Read());
            Result = password;
            Strength = $"Оценка стойкости · {bits} бит энтропии";
            ErrorMessage = string.Empty;
        }
        catch (ArgumentException error)
        {
            Result = string.Empty;
            Strength = string.Empty;
            ErrorMessage = error.Message;
        }
    }

    [RelayCommand]
    private void ResetOptions()
    {
        Options.Load(_session.Preferences.Generator);
        Result = string.Empty;
        Strength = string.Empty;
        Status = string.Empty;
        ErrorMessage = string.Empty;
    }

    [RelayCommand(CanExecute = nameof(HasResult))]
    private void Copy()
    {
        Status = string.Empty;
        try
        {
            _clipboard.Copy(Result, _session.Preferences.ClipboardSeconds);
            ErrorMessage = string.Empty;
            Status = "Пароль скопирован.";
        }
        catch (ExternalException)
        {
            ErrorMessage = "Буфер обмена занят. Повторите копирование.";
        }
    }

    private bool HasResult() => Result.Length > 0;
}
