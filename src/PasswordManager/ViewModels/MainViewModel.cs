
using CommunityToolkit.Mvvm.Input;
using PasswordManager.Infrastructure;
using PasswordManager.Models;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

public sealed partial class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;
    private readonly VaultSession _session;
    private readonly ClipboardService _clipboard;
    private VaultViewModel? _vault;
    private SettingsViewModel? _settings;
    private PasswordGeneratorViewModel? _generator;

    internal MainViewModel(INavigationService navigation, VaultSession session, ClipboardService clipboard)
    {
        _navigation = navigation;
        _session = session;
        _clipboard = clipboard;
        // Подписываемся на смену экрана, чтобы обновить свойства меню и доступность команд.
        _navigation.CurrentViewModelChanged += (_, _) =>
        {
            if (CurrentViewModel is PasswordGeneratorViewModel generator)
            {
                generator.RefreshDefaults();
            }
            OnPropertyChanged(nameof(CurrentViewModel));
            OnPropertyChanged(nameof(ShowMenu));
            OnPropertyChanged(nameof(IsUnlocked));
            OnPropertyChanged(nameof(ShowBack));
            NavigateCommand.NotifyCanExecuteChanged();
            GoBackCommand.NotifyCanExecuteChanged();
            LockCommand.NotifyCanExecuteChanged();
        };
        ShowLogin();
    }

    public ViewModelBase? CurrentViewModel => _navigation.CurrentViewModel;
    public string ApplicationName => "Менеджер паролей";
    public bool IsUnlocked => _session.IsOpen;
    public bool ShowMenu => IsUnlocked && CurrentViewModel is not EntryEditorViewModel;
    public bool ShowBack => ShowMenu && _navigation.CanGoBack;

    private void ShowLogin() => _navigation.Show(new LoginViewModel(_session, OnUnlocked), resetHistory: true);

    private void OnUnlocked()
    {
        _vault = new VaultViewModel(_session, _clipboard.Copy, EditEntry);
        _navigation.Show(_vault, resetHistory: true);
    }

    private void OnRestored()
    {
        _clipboard.Clear();
        _settings = null;
        _generator = null;
        OnUnlocked();
        _vault!.Status = "Записи и настройки восстановлены из резервной копии.";
    }

    private void EditEntry(VaultEntry? entry)
    {
        if (CurrentViewModel != _vault || _vault is null)
        {
            return;
        }

        _navigation.Show(new EntryEditorViewModel(_session, entry, CloseEditor));
    }

    private void CloseEditor(bool saved)
    {
        if (saved)
        {
            _vault!.Reload();
        }
        _navigation.GoBack();
    }

    [RelayCommand(CanExecute = nameof(CanNavigate))]
    private void Navigate(string? destination)
    {
        if (!CanNavigate(destination))
        {
            return;
        }

        switch (destination)
        {
            case nameof(VaultViewModel):
                _navigation.Show(_vault!, resetHistory: true);
                break;
            case nameof(PasswordGeneratorViewModel):
                // Оператор ??= создаёт модель лишь при первом переходе. При возврате результат генерации сохраняется.
                _generator ??= new PasswordGeneratorViewModel(_session, _clipboard);
                _navigation.Show(_generator);
                break;
            case nameof(SettingsViewModel):
            case "Backups":
                _settings ??= new SettingsViewModel(_session, OnRestored);
                if (destination == "Backups")
                {
                    _settings.OpenBackups();
                }
                _navigation.Show(_settings);
                break;
        }
    }

    private bool CanNavigate(string? destination) => ShowMenu && destination != CurrentViewModel?.GetType().Name;

    [RelayCommand(CanExecute = nameof(ShowBack))]
    private void GoBack()
    {
        if (ShowBack)
        {
            _navigation.GoBack();
        }
    }

    [RelayCommand(CanExecute = nameof(CanLock))]
    private void Lock()
    {
        if (_session.IsOpen)
        {
            _clipboard.Clear();
            _session.Lock();
            _vault = null;
            _settings = null;
            _generator = null;
            ShowLogin();
        }
    }

    private bool CanLock() => ShowMenu;
}
