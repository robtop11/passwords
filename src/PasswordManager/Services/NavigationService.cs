using PasswordManager.Infrastructure;

namespace PasswordManager.Services;

/// <summary>
/// Простая навигация по экранам: экземпляр модели представления создаётся
/// фабрикой, зарегистрированной при запуске приложения. История переходов
/// позволяет вернуться на предыдущий экран.
/// </summary>
public sealed class NavigationService : INavigationService
{
    private readonly IReadOnlyDictionary<Type, Func<ViewModelBase>> _factories;
    private readonly Stack<ViewModelBase> _history = new();

    public NavigationService(IReadOnlyDictionary<Type, Func<ViewModelBase>> factories)
    {
        _factories = factories ?? throw new ArgumentNullException(nameof(factories));
    }

    public ViewModelBase? CurrentViewModel { get; private set; }

    public bool CanGoBack => _history.Count > 0;

    public event EventHandler? CurrentViewModelChanged;

    public void NavigateTo<TViewModel>() where TViewModel : ViewModelBase
    {
        if (CurrentViewModel?.GetType() == typeof(TViewModel))
        {
            return;
        }

        if (!_factories.TryGetValue(typeof(TViewModel), out var factory))
        {
            throw new InvalidOperationException(
                $"Экран {typeof(TViewModel).Name} не зарегистрирован в навигации.");
        }

        Show(factory());
    }

    public void Show(ViewModelBase viewModel, bool resetHistory = false)
    {
        if (resetHistory)
        {
            _history.Clear();
        }
        else if (ReferenceEquals(CurrentViewModel, viewModel))
        {
            return;
        }
        else if (CurrentViewModel is not null)
        {
            _history.Push(CurrentViewModel);
        }

        SetCurrentViewModel(viewModel);
    }

    public void GoBack()
    {
        if (_history.Count == 0)
        {
            return;
        }

        SetCurrentViewModel(_history.Pop());
    }

    private void SetCurrentViewModel(ViewModelBase viewModel)
    {
        CurrentViewModel = viewModel;
        CurrentViewModelChanged?.Invoke(this, EventArgs.Empty);
    }
}
