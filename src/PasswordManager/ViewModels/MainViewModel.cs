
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

    internal MainViewModel(INavigationService navigation, VaultSession session, ClipboardService clipboard)
    {
        _navigation = navigation;
        _session = session;
        _clipboard = clipboard;
        _navigation.CurrentViewModelChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(CurrentViewModel));
            OnPropertyChanged(nameof(ShowMenu));
            NavigateCommand.NotifyCanExecuteChanged();
            GoBackCommand.NotifyCanExecuteChanged();
            LockCommand.NotifyCanExecuteChanged();
        };
        ShowLogin();
    }

    public ViewModelBase? CurrentViewModel => _navigation.CurrentViewModel;
    public string ApplicationName => "Менеджер паролей";
    public string ApplicationSubtitle => "Локальное зашифрованное хранилище";
    public bool ShowMenu => _session.IsOpen && CurrentViewModel is not EntryEditorViewModel;

    private void ShowLogin() => _navigation.Show(new LoginViewModel(_session, OnUnlocked), resetHistory: true);

    private void OnUnlocked()
    {
        _vault = new VaultViewModel(_session, _clipboard, EditEntry);
        _navigation.Show(_vault, resetHistory: true);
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
                _navigation.NavigateTo<PasswordGeneratorViewModel>();
                break;
            case nameof(SettingsViewModel):
                _navigation.NavigateTo<SettingsViewModel>();
                break;
        }
    }

    private bool CanNavigate(string? destination) => ShowMenu;

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void GoBack()
    {
        if (CanGoBack())
        {
            _navigation.GoBack();
        }
    }

    private bool CanGoBack() => ShowMenu && _navigation.CanGoBack;

    [RelayCommand(CanExecute = nameof(CanLock))]
    private void Lock()
    {
        if (_session.IsOpen)
        {
            _clipboard.Clear();
            _session.Lock();
            _vault = null;
            ShowLogin();
        }
    }

    private bool CanLock() => ShowMenu;
}
