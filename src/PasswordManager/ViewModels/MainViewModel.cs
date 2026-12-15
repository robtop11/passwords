using CommunityToolkit.Mvvm.Input;
using PasswordManager.Infrastructure;
using PasswordManager.Services;

namespace PasswordManager.ViewModels;

/// <summary>
/// Модель представления главного окна: хранит текущий экран и обрабатывает
/// переходы по боковому меню.
/// </summary>
public sealed partial class MainViewModel : ViewModelBase
{
    private readonly INavigationService _navigation;

    public MainViewModel(INavigationService navigation)
    {
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _navigation.CurrentViewModelChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(CurrentViewModel));
            GoBackCommand.NotifyCanExecuteChanged();
        };
        _navigation.NavigateTo<LoginViewModel>();
    }

    /// <summary>Экран, отображаемый в рабочей области окна.</summary>
    public ViewModelBase? CurrentViewModel => _navigation.CurrentViewModel;

    /// <summary>Название программы (шапка окна).</summary>
    public string ApplicationName => "Менеджер паролей";

    /// <summary>Подпись под названием программы.</summary>
    public string ApplicationSubtitle => "Локальное зашифрованное хранилище";

    /// <summary>Версия сборки, отображаемая в подвале меню.</summary>
    public string Version => "0.1.0";

    [RelayCommand]
    private void Navigate(string? destination)
    {
        switch (destination)
        {
            case nameof(LoginViewModel):
                _navigation.NavigateTo<LoginViewModel>();
                break;
            case nameof(VaultViewModel):
                _navigation.NavigateTo<VaultViewModel>();
                break;
            case nameof(EntryEditorViewModel):
                _navigation.NavigateTo<EntryEditorViewModel>();
                break;
            case nameof(PasswordGeneratorViewModel):
                _navigation.NavigateTo<PasswordGeneratorViewModel>();
                break;
            case nameof(SettingsViewModel):
                _navigation.NavigateTo<SettingsViewModel>();
                break;
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void GoBack() => _navigation.GoBack();

    private bool CanGoBack() => _navigation.CanGoBack;
}
