using PasswordManager.Infrastructure;

namespace PasswordManager.Services;

/// <summary>
/// Навигация между экранами приложения.
/// </summary>
public interface INavigationService
{
    /// <summary>Текущий отображаемый экран.</summary>
    ViewModelBase? CurrentViewModel { get; }

    /// <summary>Возможен ли возврат на предыдущий экран.</summary>
    bool CanGoBack { get; }

    /// <summary>Событие смены текущего экрана.</summary>
    event EventHandler? CurrentViewModelChanged;

    /// <summary>Открывает указанный экран.</summary>
    void NavigateTo<TViewModel>() where TViewModel : ViewModelBase;

    /// <summary>Открывает подготовленный экран и при необходимости очищает историю.</summary>
    void Show(ViewModelBase viewModel, bool resetHistory = false);

    /// <summary>Возвращает на предыдущий экран.</summary>
    void GoBack();
}
